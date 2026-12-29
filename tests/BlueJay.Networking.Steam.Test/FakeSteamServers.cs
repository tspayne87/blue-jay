using BlueJay.Networking.Steam.Internal;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Stands in for Steam's servers and relays, shared by the players of a test. Like with Steam nothing happens at once: it is on its way
/// until <see cref="Step"/>, and most of it then waits until the player runs callbacks
/// </summary>
internal sealed class FakeSteamServers : TimeProvider
{
  public readonly List<FakeSteamUser> Users = new();
  public readonly Dictionary<ulong, FakeLobby> Lobbies = new();
  public readonly Queue<Action> OnItsWay = new();
  public ulong LastLobby = 5000;
  public uint LastHandle = 100;

  /// <summary>
  /// If a player who does not listen turns others away, or does not even notice them. It is not known which of the two Steam does
  /// </summary>
  public bool TurnsAway = true;

  /// <summary>
  /// If lobbies turn players away when they are full or closed. Off to see if the host does that
  /// </summary>
  public bool LobbiesHaveLimits = true;

  /// <summary>
  /// Who gets a lobby when its owner leaves. By default the wrong one: who came last
  /// </summary>
  public Func<List<ulong>, ulong> PickOwner = x => x[^1];

  private long _now = 1_000_000;
  public override long TimestampFrequency => 1000;
  public override long GetTimestamp() => _now;
  public void Advance(double seconds) => _now += (long)(seconds * 1000);

  /// <summary>
  /// Delivers what is on its way
  /// </summary>
  public void Step(double seconds = 0.3)
  {
    Advance(seconds);
    for (var count = OnItsWay.Count; count > 0; --count)
      OnItsWay.Dequeue()();
  }

  public FakeSteamUser Add()
  {
    var user = new FakeSteamUser(this, 76561190000000001ul + (ulong)Users.Count);
    Users.Add(user);
    return user;
  }

  public FakeSteamUser User(ulong id) => Users.Single(x => x.Client.UserId == id);

  public void Remove(ulong lobby, ulong user)
  {
    if (!Lobbies.TryGetValue(lobby, out var found) || !found.Members.Remove(user))
      return;
    found.HostTurns.Remove(user);
    if (found.Members.Count == 0)
      Lobbies.Remove(lobby);
    else if (found.Owner == user)
      found.Owner = PickOwner(found.Members);
  }
}

internal sealed class FakeLobby
{
  public required ulong Owner;
  public required int MaxMembers;
  public readonly List<ulong> Members = new();
  public readonly Dictionary<ulong, int> HostTurns = new();
  public string? Game, Name;
  public SessionVisibility? Visibility;
  public bool Joinable = true;
}

/// <summary>
/// One side of a connection
/// </summary>
internal sealed class FakeConnection
{
  public required uint Handle;
  public required FakeSteamUser User;
  public required ISteamSocketEvents Events;
  public FakeConnection Other = null!;
  public bool Accepted, Ended;
  public readonly Queue<byte[]> Unread = new();
}

/// <summary>
/// Steam as one player sees it
/// </summary>
internal sealed class FakeSteamUser : ISteamLobbyApi, ISteamSocketsApi
{
  private readonly FakeSteamServers _servers;
  public readonly FakeSteamClient Client;
  public readonly SteamSession Session;
  public readonly Dictionary<uint, FakeConnection> Open = new();
  public readonly List<string> Log = new();
  public ISteamSocketEvents? Listener;
  public bool IsCutOff, CannotListen, CannotCreate;
  public Exception? LobbyError;
  public SessionReason? Refuse;
  public int Connects;
  public string LaunchArguments { get; set; } = string.Empty;

  public FakeSteamUser(FakeSteamServers servers, ulong id)
  {
    _servers = servers;
    Client = new FakeSteamClient { UserId = id };
    Session = new SteamSession(new SteamOptions { AppId = 480 }, Client);
  }

  /// <summary>
  /// Answers after going to the servers and back
  /// </summary>
  private Task<T> Answer<T>(Func<T> answer)
  {
    Check();
    var source = new TaskCompletionSource<T>();
    _servers.OnItsWay.Enqueue(() =>
    {
      try
      {
        var result = LobbyError != null ? throw LobbyError : answer();
        Client.Waiting.Enqueue(_ => source.SetResult(result));
      }
      catch (Exception exception)
      {
        Client.Waiting.Enqueue(_ => source.SetException(exception));
      }
    });
    return source.Task;
  }

  /// <summary>
  /// The real thing crashes when it is used after Steam closed
  /// </summary>
  private void Check() => Assert.True(Client.IsRunning, "Steam was used while it is not running");

  public Task<ulong> CreateAsync(int maxMembers) => Answer(() =>
  {
    if (CannotCreate)
      return 0ul;
    _servers.Lobbies.Add(++_servers.LastLobby, new FakeLobby { Owner = Client.UserId, MaxMembers = maxMembers, Members = { Client.UserId } });
    return _servers.LastLobby;
  });

  public Task<SessionReason?> JoinAsync(ulong lobby) => Answer(() =>
  {
    if (Refuse != null)
      return Refuse;
    if (!_servers.Lobbies.TryGetValue(lobby, out var found))
      return SessionReason.NotFound;
    if (found.Members.Contains(Client.UserId))
      return null;
    if (_servers.LobbiesHaveLimits && found.Members.Count >= found.MaxMembers)
      return SessionReason.Full;
    if (_servers.LobbiesHaveLimits && !found.Joinable)
      return SessionReason.NotAllowed;
    found.Members.Add(Client.UserId);
    return (SessionReason?)null;
  });

  public void Leave(ulong lobby)
  {
    Check();
    Log.Add($"leave {lobby}");
    _servers.Remove(lobby, Client.UserId);
  }

  private FakeLobby? Mine(ulong lobby)
  {
    Check();
    return _servers.Lobbies.TryGetValue(lobby, out var found) && found.Members.Contains(Client.UserId) ? found : null;
  }

  private FakeLobby Owned(ulong lobby)
  {
    var found = Mine(lobby);
    Assert.Equal(Client.UserId, found?.Owner); // Steam ignores it from anyone else
    return found!;
  }

  public ulong GetOwner(ulong lobby) => Mine(lobby)?.Owner ?? 0;

  public void SetOwner(ulong lobby, ulong user)
  {
    var found = Owned(lobby);
    Assert.Contains(user, found.Members);
    Log.Add($"owner {user}");
    _servers.OnItsWay.Enqueue(() =>
    {
      if (found.Owner == Client.UserId && found.Members.Contains(user))
        found.Owner = user;
    });
  }

  public SteamLobbyMember[] GetMembers(ulong lobby)
    => Mine(lobby) is { } found ? found.Members.Select(x => new SteamLobbyMember(x, found.HostTurns.GetValueOrDefault(x))).ToArray() : [];

  public void SetHostTurn(ulong lobby, int turn)
  {
    if (Mine(lobby) is { } found)
      found.HostTurns[Client.UserId] = turn;
  }

  public void Describe(ulong lobby, string game, string name)
  {
    Assert.Null(Owned(lobby).Visibility); // Nobody may find it before
    (Owned(lobby).Game, Owned(lobby).Name) = (game, name);
  }

  public void SetVisibility(ulong lobby, SessionVisibility visibility) => Owned(lobby).Visibility = visibility;

  public void SetJoinable(ulong lobby, bool joinable)
  {
    Log.Add($"joinable {joinable}");
    Owned(lobby).Joinable = joinable;
  }

  public void OpenInvite(ulong lobby)
  {
    Check();
    Log.Add($"invite {lobby}");
  }

  public Task<SteamFoundLobby[]> SearchAsync(string game) => Answer(() => _servers.Lobbies
    .Where(x => x.Value is { Visibility: SessionVisibility.Public, Joinable: true } && x.Value.Game == game && x.Value.Members.Count < x.Value.MaxMembers)
    .Select(x => new SteamFoundLobby(x.Key, x.Value.Name!, x.Value.Members.Count, x.Value.MaxMembers)).ToArray());

  public void Prepare() => Check();

  public IDisposable? Listen(ISteamSocketEvents events)
  {
    Check();
    Assert.Null(Listener);
    if (CannotListen)
      return null;
    Listener = events;
    return new Closer(this);
  }

  private sealed class Closer(FakeSteamUser user) : IDisposable
  {
    public void Dispose()
    {
      user.Listener = null;
      if (user.Client.IsRunning)
        Assert.DoesNotContain(user.Open.Values, x => x.Accepted); // They would be dropped without a reason
    }
  }

  private FakeConnection Add(ISteamSocketEvents events)
  {
    var connection = new FakeConnection { Handle = ++_servers.LastHandle, User = this, Events = events };
    Open.Add(connection.Handle, connection);
    return connection;
  }

  public uint Connect(ulong user, ISteamSocketEvents events)
  {
    Check();
    ++Connects;
    if (user == Client.UserId && Listener == null)
      return 0;
    var here = Add(events);
    _servers.OnItsWay.Enqueue(() =>
    {
      var other = _servers.Users.Find(x => x.Client.UserId == user);
      if (here.Ended || IsCutOff || other == null || other.IsCutOff || !other.Client.IsRunning)
        return;
      if (other.Listener == null)
      {
        if (_servers.TurnsAway)
          End(here, true, 1000);
        return;
      }
      var there = other.Add(other.Listener);
      (here.Other, there.Other) = (there, here);
      other.Client.Waiting.Enqueue(_ => there.Events.OnConnecting(there.Handle, Client.UserId));
    });
    return here.Handle;
  }

  public bool Accept(uint connection)
  {
    Check();
    if (!Open.TryGetValue(connection, out var here) || here.Ended)
      return false;
    here.Accepted = true;
    _servers.OnItsWay.Enqueue(() =>
    {
      if (here.Ended || here.Other.Ended)
        return;
      Client.Waiting.Enqueue(_ => here.Events.OnConnected(here.Handle));
      here.Other.User.Client.Waiting.Enqueue(_ => here.Other.Events.OnConnected(here.Other.Handle));
    });
    return true;
  }

  public void Close(uint connection, int reason)
  {
    Check();
    if (!Open.Remove(connection, out var here))
      return;
    var ended = here.Ended;
    here.Ended = true;
    if (ended)
      return;
    Client.Waiting.Enqueue(_ => here.Events.OnEnded(here.Handle, false, reason)); // Steam also tells who closed it
    _servers.OnItsWay.Enqueue(() =>
    {
      if (here.Other != null)
        End(here.Other, true, reason);
    });
  }

  /// <summary>
  /// Ends one side of a connection. What it did not read yet stays
  /// </summary>
  public static void End(FakeConnection side, bool byOther, int reason)
  {
    if (side.Ended)
      return;
    side.Ended = true;
    side.User.Client.Waiting.Enqueue(_ => side.Events.OnEnded(side.Handle, byOther, reason));
  }

  public bool Send(uint connection, ReadOnlySpan<byte> data, Delivery delivery)
  {
    Check();
    if (!Open.TryGetValue(connection, out var here) || here.Ended || data.Length > 512 * 1024)
      return false;
    var copy = data.ToArray();
    _servers.OnItsWay.Enqueue(() =>
    {
      if (!here.Ended && !here.Other.Ended) // Closing right away loses it
        here.Other.Unread.Enqueue(copy);
    });
    return true;
  }

  public bool Receive(uint connection)
  {
    Check();
    if (!Open.TryGetValue(connection, out var here) || !here.Unread.TryDequeue(out var data))
      return false;
    here.Events.OnReceived(connection, data);
    return true;
  }

  public int? GetPing(uint connection) => Open.ContainsKey(connection) ? 25 : null;

  /// <summary>
  /// Pulls the plug: both sides time out and Steam takes the player out of every lobby
  /// </summary>
  public void CutOff()
  {
    IsCutOff = true;
    foreach (var here in Open.Values)
    {
      if (here.Other != null)
        End(here.Other, false, 4001);
      End(here, false, 5003);
    }
    foreach (var lobby in _servers.Lobbies.Keys.ToArray())
      _servers.Remove(lobby, Client.UserId);
  }
}
