using System.Globalization;
using BlueJay.Networking.Connectors;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// The connections of one session. Every player is in the same Steam lobby, which is how others find it, and clients connect to the host
/// over Steam's relays
/// </summary>
/// <remarks>
/// Steam knows an owner of the lobby and nothing of a host. The host owns the lobby and writes its name in it, which is how new players
/// find it. Nobody else can do that, so no other member can pretend to be the host. Players who already are in the session connect to the
/// next host by its Steam id. When the host leaves Steam gives the lobby to any member, so if that is not the next host they pass it on,
/// see <see cref="KeepOwner"/>.
/// Everything here runs on the game thread.
/// </remarks>
internal sealed class SteamLink : INetworkLink, ISteamSocketEvents
{
  /// <summary>
  /// Added to our reasons to close a connection. Steam lets games use 1000 to 1999, and uses 1000 itself when there is none
  /// </summary>
  private const int FirstReason = 1100;

  /// <summary>
  /// The most members Steam allows in a lobby
  /// </summary>
  private const int MaxMembers = 250;

  /// <summary>
  /// The most connections that may wait for <see cref="HoldTime"/>
  /// </summary>
  private const int MaxHeld = 32;

  /// <summary>
  /// How long to wait for someone who connects to show up in the lobby. Steam can tell about both in any order
  /// </summary>
  private static readonly TimeSpan HoldTime = TimeSpan.FromSeconds(3);

  /// <summary>
  /// How long to look for the host of a lobby
  /// </summary>
  private static readonly TimeSpan JoinTime = TimeSpan.FromSeconds(10);

  /// <summary>
  /// How long to try one connection to the next host. It may have asked before that listened, and Steam does not say if it then notices
  /// </summary>
  private static readonly TimeSpan AttemptTime = TimeSpan.FromSeconds(4);

  /// <summary>
  /// How long to wait before trying to connect again, and between looks at who owns the lobby
  /// </summary>
  private static readonly TimeSpan RetryTime = TimeSpan.FromSeconds(0.25);

  /// <summary>
  /// How long to wait for Steam after passing the lobby on, before doing it again
  /// </summary>
  private static readonly TimeSpan OwnerTime = TimeSpan.FromSeconds(1);

  /// <summary>
  /// The connection to Steam
  /// </summary>
  private readonly SteamSession _session;

  /// <summary>
  /// Steam's lobbies
  /// </summary>
  private readonly ISteamLobbyApi _lobbies;

  /// <summary>
  /// Steam's connections
  /// </summary>
  private readonly ISteamSocketsApi _sockets;

  /// <summary>
  /// Which links are in which lobby
  /// </summary>
  private readonly SteamLobbyVisits _visits;

  /// <summary>
  /// The clock for waiting
  /// </summary>
  private readonly TimeProvider _time;

  /// <summary>
  /// What to report to
  /// </summary>
  private readonly INetworkLinkEvents _events;

  /// <summary>
  /// The open connections by their number
  /// </summary>
  private readonly Dictionary<int, Connection> _connections = new();

  /// <summary>
  /// The open connections by what Steam knows them by
  /// </summary>
  private readonly Dictionary<uint, Connection> _byHandle = new();

  /// <summary>
  /// Host only: who wants to connect and is not in the lobby yet, and until when they can show up
  /// </summary>
  private readonly Dictionary<uint, (ulong User, long Deadline)> _held = new();

  /// <summary>
  /// Host only: who was accepted and is not connected yet
  /// </summary>
  private readonly Dictionary<uint, ulong> _accepted = new();

  /// <summary>
  /// The number of the last connection
  /// </summary>
  private int _lastId;

  /// <summary>
  /// The lobby, 0 until there is one
  /// </summary>
  private ulong _lobby;

  /// <summary>
  /// If the player is in the lobby
  /// </summary>
  private bool _isInLobby;

  /// <summary>
  /// Host only: what others connect to
  /// </summary>
  private IDisposable? _listener;

  /// <summary>
  /// Client only: if there is no connection to a host and there should be
  /// </summary>
  private bool _isSeeking;

  /// <summary>
  /// Client only: until when to look for the host of a lobby. Not used for the next host
  /// </summary>
  private long _joinDeadline;

  /// <summary>
  /// Client only: the next host, 0 while joining
  /// </summary>
  private ulong _movingTo;

  /// <summary>
  /// Client only: the host, once connected
  /// </summary>
  private ulong _host;

  /// <summary>
  /// Client only: the connection that is being made, 0 if there is none
  /// </summary>
  private uint _attempt;

  /// <summary>
  /// Client only: who <see cref="_attempt"/> is to
  /// </summary>
  private ulong _attemptTo;

  /// <summary>
  /// Client only: when to give up on <see cref="_attempt"/>
  /// </summary>
  private long _attemptDeadline;

  /// <summary>
  /// Client only: when to make the next attempt
  /// </summary>
  private long _nextAttempt;

  /// <summary>
  /// When to look at who owns the lobby again
  /// </summary>
  private long _nextOwnerCheck;

  /// <summary>
  /// Host only: who gets the lobby, 0 when this host is not leaving
  /// </summary>
  private ulong _next;

  /// <summary>
  /// Client only: how often the lobby was passed on without knowing who hosts
  /// </summary>
  private int _passes;

  /// <summary>
  /// Host only: what the game wants the lobby to be, null when it can stay as it is
  /// </summary>
  private bool? _joinable;

  /// <summary>
  /// The callback runs of the session at the last update
  /// </summary>
  private int _seenRuns;

  /// <summary>
  /// If nothing may be reported anymore
  /// </summary>
  private bool _isSilent;

  /// <summary>
  /// If this was disposed
  /// </summary>
  private bool _isDisposed;

  /// <summary>
  /// Creates the link, which does nothing until it hosts or joins
  /// </summary>
  /// <param name="session">The connection to Steam</param>
  /// <param name="lobbies">Steam's lobbies</param>
  /// <param name="sockets">Steam's connections</param>
  /// <param name="visits">Which links are in which lobby</param>
  /// <param name="time">The clock for waiting</param>
  /// <param name="events">What to report to</param>
  public SteamLink(
    SteamSession session, ISteamLobbyApi lobbies, ISteamSocketsApi sockets, SteamLobbyVisits visits, TimeProvider time, INetworkLinkEvents events)
  {
    _session = session;
    _lobbies = lobbies;
    _sockets = sockets;
    _visits = visits;
    _time = time;
    _events = events;
    _seenRuns = session.Runs;
    session.Closed += OnSteamClosed;
    sockets.Prepare();
  }

  /// <summary>
  /// Makes a lobby, and starts accepting connections
  /// </summary>
  /// <param name="options">How to host</param>
  /// <param name="game">What a search looks for</param>
  public void Host(HostOptions options, string game)
    => Ask(_lobbies.CreateAsync(Math.Min(options.MaxPlayers, MaxMembers)), 0ul, lobby =>
    {
      if (lobby == 0)
      {
        Fail(SessionReason.Unavailable);
        return;
      }

      _visits.Begin(lobby);
      if (_isSilent)
      {
        _visits.End(lobby); // Left in the meantime
        return;
      }

      (_lobby, _isInLobby) = (lobby, true);
      _lobbies.Describe(lobby, game, options.Name);
      Listen();
      if (!_isSilent)
        _lobbies.SetVisibility(lobby, options.Visibility); // Last, nobody can see it before
    });

  /// <summary>
  /// Enters a lobby, and connects to whoever hosts there
  /// </summary>
  public void Join(ulong lobby)
  {
    _visits.Begin(lobby);
    _lobby = lobby;
    Ask(_lobbies.JoinAsync(lobby), SessionReason.Error, refused =>
    {
      if (_isSilent || refused != null)
      {
        _visits.End(lobby); // Refused, or left in the meantime
        Fail(refused ?? SessionReason.Left);
      }
      else
      {
        _isInLobby = true;
        _isSeeking = true;
        _joinDeadline = After(JoinTime);
      }
    });
  }

  /// <inheritdoc />
  public void Update()
  {
    if (_isSilent)
      return;

    // While the game closes no view is running, but the end of a connection still has to be noticed
    if (_session.Runs == _seenRuns)
      _session.Update(null);
    _seenRuns = _session.Runs;
    if (_isSilent)
      return;

    var now = _time.GetTimestamp();
    CheckHeld(now);
    Read();
    if (_isSeeking)
      Seek(now);
    if (!_isSilent && _isInLobby && now >= _nextOwnerCheck)
      KeepOwner(now);
  }

  /// <inheritdoc />
  public bool Send(int connection, ReadOnlySpan<byte> data, Delivery delivery)
    => _session.IsReady && _connections.TryGetValue(connection, out var found) && found.Ended == null
      && _sockets.Send(found.Handle, data, delivery);

  /// <inheritdoc />
  public void Disconnect(int connection, SessionReason reason)
  {
    if (!_connections.TryGetValue(connection, out var found))
      return;
    Forget(found);
    Close(found.Handle, reason);
  }

  /// <inheritdoc />
  public void SetJoinable(bool joinable)
  {
    _joinable = joinable;
    _nextOwnerCheck = 0;
  }

  /// <inheritdoc />
  public int? GetPing(int connection)
    => _session.IsReady && _connections.TryGetValue(connection, out var found) ? _sockets.GetPing(found.Handle) : null;

  /// <inheritdoc />
  public string? GetAddress(int connection)
    => _connections.TryGetValue(connection, out var found) ? found.User.ToString(CultureInfo.InvariantCulture) : null;

  /// <inheritdoc />
  public string GetSource(int connection) => GetAddress(connection) ?? string.Empty; // Steam proves who it is

  /// <inheritdoc />
  public void HandOver(int connection)
  {
    if (!_connections.TryGetValue(connection, out var found))
      return;
    _next = found.User;
    _nextOwnerCheck = 0;
    if (!_isSilent && _session.IsReady)
      KeepOwner(_time.GetTimestamp());
  }

  /// <inheritdoc />
  public string MoveTo(string address)
  {
    // Without a next host this waits until the session gives up
    _isSeeking = ulong.TryParse(address, NumberStyles.None, CultureInfo.InvariantCulture, out _movingTo) && _movingTo != 0;
    _host = _movingTo;
    _nextAttempt = 0;
    _nextOwnerCheck = 0;
    return LobbyAddress; // The lobby stays the same
  }

  /// <inheritdoc />
  public void TakeOver(HostOptions options)
  {
    _isSeeking = false;
    _nextOwnerCheck = 0;
    Listen();
  }

  /// <inheritdoc />
  public void Dispose()
  {
    if (_isDisposed)
      return;
    _isDisposed = true;
    _isSilent = true;
    _session.Closed -= OnSteamClosed;

    // Closing the socket first would drop the connections without telling anyone why
    foreach (var handle in _byHandle.Keys.Concat(_held.Keys).Concat(_accepted.Keys).Append(_attempt))
      Close(handle, SessionReason.Left);
    _byHandle.Clear();
    _connections.Clear();
    _held.Clear();
    _accepted.Clear();
    _listener?.Dispose();
    if (_isInLobby)
      _visits.End(_lobby);
  }

  /// <summary>
  /// The address others can join with
  /// </summary>
  private string LobbyAddress => _lobby.ToString(CultureInfo.InvariantCulture);

  /// <summary>
  /// Lets others connect from now on
  /// </summary>
  private void Listen()
  {
    _listener = _session.IsReady ? _sockets.Listen(this) : null;
    if (_listener == null)
    {
      Fail(SessionReason.Unavailable);
      return;
    }
    if (_lobbies.GetOwner(_lobby) == _session.UserId.Value)
      _lobbies.SetHost(_lobby, _session.UserId.Value); // Otherwise once it is ours, see KeepOwner
    _events.Started(LobbyAddress);
  }

  /// <summary>
  /// Waits for an answer from Steam. It comes on the game thread, and also after this was disposed
  /// </summary>
  /// <param name="question">What was asked</param>
  /// <param name="failed">The answer when asking threw</param>
  /// <param name="answer">Gets the answer</param>
  private void Ask<T>(Task<T> question, T failed, Action<T> answer)
    => question.ContinueWith(done => _session.Post(() =>
    {
      var exception = done.Exception?.GetBaseException(); // Reading it is what counts as handling it
      if (!_isSilent && exception != null)
        _events.Error(exception);
      answer(done.IsCompletedSuccessfully ? done.Result : failed);
    }), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);

  /// <summary>
  /// Host: lets those in who are in the lobby, and only them. Otherwise anyone who knows the host could connect to a private session
  /// </summary>
  private void CheckHeld(long now)
  {
    if (_held.Count == 0)
      return;
    var members = _lobbies.GetMembers(_lobby);
    foreach (var (handle, (user, deadline)) in _held)
      if (members.Contains(user))
      {
        _held.Remove(handle);
        if (_sockets.Accept(handle))
          _accepted.Add(handle, user);
        else
          Close(handle, SessionReason.Error);
      }
      else if (now >= deadline)
      {
        _held.Remove(handle);
        Close(handle, SessionReason.NotAllowed);
      }
  }

  /// <summary>
  /// Reads what came in, for as long as there is room. The rest stays with Steam, which then slows the sender down
  /// </summary>
  private void Read()
  {
    // Removing from a dictionary while walking it is allowed
    foreach (var connection in _connections.Values)
    {
      while (_events.HasRoom(connection.Id))
        if (!_sockets.Receive(connection.Handle))
        {
          // Only now, as the last messages can come after Steam said that the connection ended
          if (connection.Ended is not { } reason)
            break;
          Forget(connection);
          Close(connection.Handle, SessionReason.Left);
          _events.Disconnected(connection.Id, reason);
          break;
        }
    }
  }

  /// <summary>
  /// Client: tries to connect to the host
  /// </summary>
  private void Seek(long now)
  {
    if (_movingTo == 0 && now >= _joinDeadline)
    {
      Fail(SessionReason.NotFound);
      return;
    }

    var host = _movingTo != 0 ? _movingTo : FindHost();
    if (_isSilent)
      return;
    if (_attempt != 0)
    {
      // Someone else can become the host while joining
      if ((host == 0 || host == _attemptTo) && (_movingTo == 0 || now < _attemptDeadline))
        return;
      var old = _attempt;
      _attempt = 0;
      Close(old, SessionReason.Left);
    }
    if (host == 0 || now < _nextAttempt)
      return;

    _attempt = _sockets.Connect(host, this);
    _attemptTo = host;
    _attemptDeadline = now + Ticks(AttemptTime);
    _nextAttempt = now + Ticks(RetryTime);
  }

  /// <summary>
  /// Client: who hosts the lobby that was just entered, 0 if that is not known yet
  /// </summary>
  private ulong FindHost()
  {
    // After a change of host they are different for a moment, and then it is not known who is right
    var host = _lobbies.GetHost(_lobby);
    if (host != 0 && host == _lobbies.GetOwner(_lobby))
      return host;
    if (_lobbies.GetMembers(_lobby).Length == 1)
      Fail(SessionReason.NotFound); // Everyone left just now
    return 0;
  }

  /// <summary>
  /// Makes sure that the host owns the lobby, and that the owner shows it the way the game wants
  /// </summary>
  private void KeepOwner(long now)
  {
    _nextOwnerCheck = now + Ticks(RetryTime);
    var self = _session.UserId.Value;
    if (_lobbies.GetOwner(_lobby) != self)
      return;

    if (_next != 0)
    {
      // Nobody hosts for a moment. That also tells the next host to keep the lobby
      if (_lobbies.GetMembers(_lobby).Contains(_next))
      {
        _lobbies.SetHost(_lobby, 0);
        PassOn(_next);
      }
    }
    else if (_listener != null)
    {
      if (_lobbies.GetHost(_lobby) != self)
        _lobbies.SetHost(_lobby, self);
      if (_joinable is { } joinable)
        _lobbies.SetJoinable(_lobby, joinable);
      _joinable = null;
    }
    else if (_host != 0)
    {
      var isForUs = _movingTo == 0 && _lobbies.GetHost(_lobby) == 0; // From the host, who is leaving
      if (!isForUs && _host != self && _lobbies.GetMembers(_lobby).Contains(_host))
        PassOn(_host);
    }
    else if (_isSeeking && _lobbies.GetMembers(_lobby).Where(x => x != self).ToArray() is { Length: > 0 } others)
    {
      // Got it while joining, from a host who just left. One of the others knows who is next, and only the owner can tell
      PassOn(others[_passes++ % others.Length]);
    }

    void PassOn(ulong user)
    {
      _lobbies.SetOwner(_lobby, user);
      _nextOwnerCheck = now + Ticks(OwnerTime);
    }
  }

  /// <summary>
  /// Reports that this does not work, and nothing after it
  /// </summary>
  private void Fail(SessionReason reason)
  {
    if (!_isSilent)
      _events.Failed(reason);
    _isSilent = true;
    _isSeeking = false;
  }

  /// <summary>
  /// Steam is gone, and everything with it
  /// </summary>
  private void OnSteamClosed() => Fail(SessionReason.Unavailable);

  /// <summary>
  /// Closes a connection right away
  /// </summary>
  private void Close(uint handle, SessionReason reason)
  {
    if (handle != 0 && _session.IsReady)
      _sockets.Close(handle, FirstReason + (int)reason);
  }

  /// <summary>
  /// Takes a connection out of the lists
  /// </summary>
  private void Forget(Connection connection)
  {
    _connections.Remove(connection.Id);
    _byHandle.Remove(connection.Handle);
  }

  /// <summary>
  /// Reports a new connection
  /// </summary>
  private void Add(uint handle, ulong user)
  {
    var connection = new Connection(++_lastId, handle, user);
    _connections.Add(connection.Id, connection);
    _byHandle.Add(handle, connection);
    _events.Connected(connection.Id);
  }

  /// <summary>
  /// Turns Steam's reasons into ours
  /// </summary>
  private static SessionReason ReadReason(bool byOther, int reason)
  {
    if (!byOther)
      return SessionReason.TimedOut;
    var ours = reason - FirstReason;
    return ours is >= 0 and <= byte.MaxValue && Enum.IsDefined((SessionReason)ours) ? (SessionReason)ours : SessionReason.Left;
  }

  /// <summary>
  /// The timestamp a while from now
  /// </summary>
  private long After(TimeSpan time) => _time.GetTimestamp() + Ticks(time);

  /// <summary>
  /// A time in the units of the timestamps
  /// </summary>
  private long Ticks(TimeSpan time) => (long)(time.TotalSeconds * _time.TimestampFrequency);

  /// <inheritdoc />
  void ISteamSocketEvents.OnConnecting(uint connection, ulong user)
  {
    if (_isSilent || _listener == null || user == 0 || _held.Count >= MaxHeld)
      Close(connection, SessionReason.NotAllowed);
    else
      _held.Add(connection, (user, After(HoldTime)));
  }

  /// <inheritdoc />
  void ISteamSocketEvents.OnConnected(uint connection)
  {
    if (_accepted.Remove(connection, out var user))
      Add(connection, user);
    else if (_attempt == connection && connection != 0)
    {
      _attempt = 0;
      _isSeeking = false;
      _host = _attemptTo;
      Add(connection, _attemptTo);
    }
  }

  /// <inheritdoc />
  void ISteamSocketEvents.OnEnded(uint connection, bool byOther, int reason)
  {
    if (_byHandle.TryGetValue(connection, out var found))
    {
      found.Ended ??= ReadReason(byOther, reason);
      return;
    }

    if (_attempt == connection && connection != 0)
    {
      _attempt = 0;
      _nextAttempt = After(RetryTime);
      if (_movingTo == 0 && byOther && reason == FirstReason + (int)SessionReason.NotAllowed)
        Fail(SessionReason.NotAllowed); // Trying again would not change that
    }
    else if (!_held.Remove(connection) && !_accepted.Remove(connection))
      return; // Closed here
    Close(connection, SessionReason.Left);
  }

  /// <inheritdoc />
  void ISteamSocketEvents.OnReceived(uint connection, ReadOnlySpan<byte> data)
  {
    if (_byHandle.TryGetValue(connection, out var found))
      _events.Received(found.Id, data);
  }

  /// <summary>
  /// One open connection
  /// </summary>
  /// <param name="id">Its number</param>
  /// <param name="handle">What Steam knows it by</param>
  /// <param name="user">The other side</param>
  private sealed class Connection(int id, uint handle, ulong user)
  {
    /// <summary>
    /// Its number
    /// </summary>
    public int Id { get; } = id;

    /// <summary>
    /// What Steam knows it by
    /// </summary>
    public uint Handle { get; } = handle;

    /// <summary>
    /// The other side
    /// </summary>
    public ulong User { get; } = user;

    /// <summary>
    /// Why it ended, null while it works. It can still have messages to read
    /// </summary>
    public SessionReason? Ended { get; set; }
  }
}
