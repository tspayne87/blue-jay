using System.Globalization;
using BlueJay.Networking.Connectors;
using BlueJay.Networking.Events;

namespace BlueJay.Networking.Internal;

/// <summary>
/// The rules of one session, the same for every connector. It is used once: hosted or joined, then left or ended
/// </summary>
/// <remarks>
/// Links report from any thread into an inbox. Everything here runs on the game thread, one report at a time. A client can become the
/// host in the middle of it, so both are the same class.
/// </remarks>
internal sealed partial class NetworkSession
{
  /// <summary>
  /// Starts every hello, so something that is not this library is noticed
  /// </summary>
  private static ReadOnlySpan<byte> Marker => "BJNT"u8;

  /// <summary>
  /// The version of the packets, raise it when they change
  /// </summary>
  private const byte ProtocolVersion = 1;

  /// <summary>
  /// The most characters in the game id, the game version and the name of a session
  /// </summary>
  internal const int MaxTextLength = 128;

  /// <summary>
  /// The most connections that may be waiting to say hello, and the most from one source that may wait after they were refused
  /// </summary>
  private const int MaxPending = 8;

  /// <summary>
  /// How long a connection gets to say hello
  /// </summary>
  private static readonly TimeSpan HelloTimeout = TimeSpan.FromSeconds(5);

  /// <summary>
  /// How long connecting to a host may take
  /// </summary>
  private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(20);

  /// <summary>
  /// How long a connected host gets to answer the hello
  /// </summary>
  private static readonly TimeSpan WelcomeTimeout = TimeSpan.FromSeconds(10);

  /// <summary>
  /// How long to wait for the answer to a goodbye
  /// </summary>
  internal static readonly TimeSpan GoodbyeTimeout = TimeSpan.FromSeconds(1);

  /// <summary>
  /// The game's settings
  /// </summary>
  private readonly NetworkOptions _options;

  /// <summary>
  /// The types of messages by their id
  /// </summary>
  private readonly Dictionary<ushort, NetworkMessageType> _types;

  /// <summary>
  /// The clock for timeouts
  /// </summary>
  private readonly TimeProvider _time;

  /// <summary>
  /// Where the events go
  /// </summary>
  private readonly NetworkEvents _events;

  /// <summary>
  /// The local player's name, used when joining and once the session is over
  /// </summary>
  private string _playerName;

  /// <summary>
  /// Builds the packets
  /// </summary>
  private readonly PacketWriter _writer = new();

  /// <summary>
  /// Holds a message while it is put in a packet
  /// </summary>
  private readonly NetworkWriter _message = new();

  /// <summary>
  /// Everyone in the session, who joined first comes first. Replaced when it changes, so a loop over it can kick players
  /// </summary>
  private NetworkPlayer[] _players;

  /// <summary>
  /// The connections, null before and after the session
  /// </summary>
  private INetworkLink? _link;

  /// <summary>
  /// What the link reports to
  /// </summary>
  private NetworkInbox? _inbox;

  /// <summary>
  /// The name of the connector
  /// </summary>
  private string _connector = string.Empty;

  /// <summary>
  /// How the session is hosted. A client gets this too, in case it becomes the host
  /// </summary>
  private HostOptions _hostOptions = new();

  /// <summary>
  /// Connections that could not take a reliable packet
  /// </summary>
  private readonly HashSet<int> _stuck = new();

  /// <inheritdoc cref="INetworkPeer.State" />
  public NetworkState State { get; private set; }

  /// <inheritdoc cref="INetworkPeer.IsHost" />
  public bool IsHost => State != NetworkState.Joining && LocalPlayer.IsHost;

  /// <inheritdoc cref="INetworkPeer.Players" />
  public IReadOnlyList<NetworkPlayer> Players => _players;

  /// <inheritdoc cref="INetworkPeer.LocalPlayer" />
  public NetworkPlayer LocalPlayer { get; private set; }

  /// <inheritdoc cref="INetworkPeer.HostPlayer" />
  public NetworkPlayer HostPlayer { get; private set; }

  /// <inheritdoc cref="INetworkPeer.Address" />
  public NetworkAddress? Address { get; private set; }

  /// <inheritdoc cref="INetworkPeer.IsJoinable" />
  public bool IsJoinable { get; private set; } = true;

  /// <summary>
  /// How many reports are waiting to be handled
  /// </summary>
  public int Waiting => _inbox?.Count ?? 0;

  /// <summary>
  /// If the only connection is the one to the host
  /// </summary>
  private bool IsClient => State is NetworkState.Joining or NetworkState.Joined or NetworkState.ChangingHost;

  /// <summary>
  /// Creates a session with only the local player in it
  /// </summary>
  /// <param name="options">The game's settings</param>
  /// <param name="types">The types of messages by their id</param>
  /// <param name="time">The clock for timeouts</param>
  /// <param name="events">Where the events go</param>
  /// <param name="playerName">The local player's name, already checked</param>
  public NetworkSession(
    NetworkOptions options, Dictionary<ushort, NetworkMessageType> types, TimeProvider time, NetworkEvents events, string playerName)
  {
    _options = options;
    _types = types;
    _time = time;
    _events = events;
    _playerName = playerName;
    LocalPlayer = HostPlayer = new NetworkPlayer(0, playerName, true, true);
    _players = [LocalPlayer];
  }

  /// <summary>
  /// Starts hosting
  /// </summary>
  /// <param name="connector">The connector to use</param>
  /// <param name="options">How to host, already checked</param>
  /// <returns>Will return false when it cannot start</returns>
  public bool Host(INetworkConnector connector, HostOptions options)
  {
    if (!Open(connector, inbox => connector.Host(options, inbox)))
      return false;
    _hostOptions = options;
    _nextId = 1;
    State = NetworkState.Starting;
    return true;
  }

  /// <summary>
  /// Starts joining
  /// </summary>
  /// <param name="connector">The connector to use</param>
  /// <param name="address">Where the session is</param>
  /// <returns>Will return false when it cannot start</returns>
  public bool Join(INetworkConnector connector, NetworkAddress address)
  {
    if (!Open(connector, inbox => connector.Join(address.Value, inbox)))
      return false;
    Address = address;
    _joinDeadline = After(ConnectTimeout);
    State = NetworkState.Joining;
    return true;
  }

  /// <summary>
  /// Ends the session for the game. When this is the host and someone can take over, it goes on handing over
  /// </summary>
  /// <returns>Will return what is left to do, null when that is nothing</returns>
  public ILeaving? Leave()
  {
    if (State == NetworkState.Hosting && (_nextHost != null || _absent.Count > 0))
    {
      StartHandover();
      return this;
    }

    var connections = new HashSet<int>(_clients.Keys);
    if (IsClient && _hostConnection != 0)
      connections.Add(_hostConnection);
    var leaving = SayGoodbyeToAll(connections, State == NetworkState.Hosting ? SessionReason.HostLeft : SessionReason.Left, After(GoodbyeTimeout));
    State = NetworkState.Offline;
    return leaving;
  }

  /// <summary>
  /// Changes the local player's name. Others only get to know it by joining
  /// </summary>
  /// <param name="name">The name, already checked</param>
  public void Rename(string name)
  {
    _playerName = name;
    if (State == NetworkState.Offline)
      LocalPlayer.Name = name;
  }

  /// <inheritdoc cref="INetworkPeer.SetReady" />
  public bool SetReady(bool ready)
  {
    if (State is NetworkState.Starting or NetworkState.Joining)
      return false;
    if (LocalPlayer.IsReady == ready)
      return true;

    LocalPlayer.IsReady = ready;
    Raise(new PlayerChangedEvent(LocalPlayer));
    if (State == NetworkState.Hosting)
      TellReady(LocalPlayer);
    else if (State == NetworkState.Joined)
      Send(_hostConnection, _writer.Start(PacketKind.Ready).Flag(ready).Packet, Delivery.Reliable);
    return true;
  }

  /// <inheritdoc cref="INetworkPeer.Kick" />
  public bool Kick(NetworkPlayer player)
  {
    ArgumentNullException.ThrowIfNull(player);
    if (State != NetworkState.Hosting || player.IsHost || FindPlayer(player.Id) != player)
      return false;

    if (_clients.ContainsKey(player.Connection))
      SayGoodbye(player.Connection, SessionReason.Kicked);
    RemovePlayer(player, SessionReason.Kicked);
    return true;
  }

  /// <inheritdoc cref="INetworkPeer.SetJoinable" />
  public bool SetJoinable(bool joinable)
  {
    if (State != NetworkState.Hosting)
      return false;
    if (IsJoinable != joinable)
    {
      IsJoinable = joinable;
      _link!.SetJoinable(joinable);
      TellClients(_writer.Start(PacketKind.Joinable).Flag(joinable).Packet);
    }
    return true;
  }

  /// <inheritdoc cref="INetworkPeer.GetPing" />
  public int? GetPing(NetworkPlayer player)
  {
    ArgumentNullException.ThrowIfNull(player);
    if (_link == null || player.IsLocal || FindPlayer(player.Id) != player)
      return null;
    if (State == NetworkState.Hosting)
      return _link.GetPing(player.Connection);
    return player.IsHost ? _link.GetPing(_hostConnection) : null;
  }

  /// <summary>
  /// Sends a message the game dispatched, before any of the game's listeners get it
  /// </summary>
  /// <param name="type">The type of the message</param>
  /// <param name="message">The message</param>
  /// <returns>Will return true if the listeners on this computer get it too</returns>
  internal bool OnDispatched<T>(NetworkMessageType type, NetworkMessage<T> message)
    where T : INetworkMessage<T>
  {
    if (message.IsReceived)
      return true;

    message.Sender = LocalPlayer;
    if (State == NetworkState.Joining)
      return Report($"{type.Type.Name} was dispatched before the session was joined");
    if (type.Rule == NetworkRule.HostOnly && !IsHost)
      return Report($"Only the host can send {type.Type.Name}");

    // The host is looked up when it is sent, as it can change before that
    var toHost = message.Receiver == MessageReceiver.Host;
    var player = message.Player;
    if (player != null && FindPlayer(player.Id) != player)
      return false; // They left

    // Nobody to send it to, but who gets it here has to be the same as in a session
    if (State is NetworkState.Offline or NetworkState.Starting || player == LocalPlayer || (toHost && IsHost))
      return true;

    _message.Clear();
    message.Data.Write(_message);
    var limit = type.Delivery == Delivery.Reliable ? NetworkLimits.MaxReliableSize : NetworkLimits.MaxUnreliableSize;
    if (_message.Length > limit)
      return Report($"{type.Type.Name} has {_message.Length} bytes, the most is {limit}");

    if (State == NetworkState.Hosting)
      SendMessage(LocalPlayer, player, type.Id, _message.Written, type.Delivery);
    else
      SendMessageToHost(message.Receiver, player, type.Id, _message.Written, type.Delivery);
    return !toHost && player == null;
  }

  /// <summary>
  /// Lets the link do what it has to do on the game thread
  /// </summary>
  public void UpdateLink() => _link?.Update();

  /// <summary>
  /// Handles the oldest thing the link reported
  /// </summary>
  /// <returns>Will return false if there is nothing</returns>
  public bool HandleNext()
  {
    if (_inbox == null || !_inbox.TryTake(out var report))
      return false;
    Handle(report);
    return true;
  }

  /// <summary>
  /// Ends what took too long. Only call it when nothing is waiting to be handled
  /// </summary>
  public void CheckTimeouts()
  {
    if (State == NetworkState.Offline)
      return;
    var now = _time.GetTimestamp();
    if (State == NetworkState.Joining && now >= _joinDeadline)
      End(SessionReason.TimedOut);
    else if (_isMoving && now >= _moveDeadline)
      End(SessionReason.HostLeft);
    else if (State == NetworkState.ChangingHost && !_isMoving && now >= _moveDeadline)
      LoseHost(); // It said it is leaving, and then never did
    else if (_isMaybeCutOff && now >= _moveDeadline && _absent.Count > 0)
      End(SessionReason.TimedOut);
    if (State == NetworkState.Offline)
      return;

    // Removing from a dictionary while walking it is allowed
    foreach (var (connection, waiting) in _pending)
      if (now >= waiting.Deadline)
      {
        _pending.Remove(connection);
        Close(connection, SessionReason.TimedOut);
      }
    foreach (var (connection, closing) in _closing)
      if (now >= closing.Deadline)
      {
        _closing.Remove(connection);
        Close(connection, closing.Reason);
      }
    CheckAbsent(now);
    CheckStuck(now);
  }

  /// <summary>
  /// Makes a name safe to show on one line
  /// </summary>
  public static string CleanName(string name) => CleanText(name, NetworkLimits.MaxNameLength) is { Length: > 0 } clean ? clean : "Player";

  /// <summary>
  /// Makes text from another computer safe to show on one line: without line breaks, and without what turns the text around it
  /// </summary>
  /// <param name="text">The text</param>
  /// <param name="length">The most characters to keep</param>
  public static string CleanText(string text, int length)
  {
    var clean = string.Concat(text.Where(IsVisible));
    clean = TrimEnds(clean);
    if (clean.Length <= length)
      return clean;

    // Not between the two halves of an emoji
    if (char.IsHighSurrogate(clean[length - 1]))
      --length;
    return TrimEnds(clean[..length]);
  }

  /// <summary>
  /// Takes spaces off both ends, and what joins letters or emojis, as nobody would see a name of only those
  /// </summary>
  private static string TrimEnds(string text)
  {
    var (start, end) = (0, text.Length);
    while (start < end && IsEmpty(text[start]))
      ++start;
    while (end > start && IsEmpty(text[end - 1]))
      --end;
    return text[start..end];

    static bool IsEmpty(char letter) => char.IsWhiteSpace(letter) || letter is '\u200c' or '\u200d';
  }

  /// <summary>
  /// If a character belongs in a name
  /// </summary>
  private static bool IsVisible(char letter) => letter is '\u200c' or '\u200d' || char.GetUnicodeCategory(letter)
    is not (UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator);

  /// <summary>
  /// Opens the link
  /// </summary>
  private bool Open(INetworkConnector connector, Func<NetworkInbox, INetworkLink?> open)
  {
    var inbox = new NetworkInbox(_options.MaxWaitingBytes);
    _link = open(inbox);
    if (_link == null)
      return false;
    _inbox = inbox;
    _connector = connector.Name;
    return true;
  }

  /// <summary>
  /// Handles one thing the link reported
  /// </summary>
  private void Handle(in NetworkReport report)
  {
    switch (report.Kind)
    {
      case ReportKind.Started when State == NetworkState.ChangingHost:
        OnTakenOver(new NetworkAddress(_connector, report.Address!));
        break;

      case ReportKind.Started when State == NetworkState.Starting:
        Address = new NetworkAddress(_connector, report.Address!);
        State = NetworkState.Hosting;
        Raise(new PeerStartedEvent(LocalPlayer));
        break;

      case ReportKind.Failed:
        End(State == NetworkState.ChangingHost ? SessionReason.HostLeft : report.Reason);
        break;

      case ReportKind.Connected:
        if (IsClient)
          OnHostConnected(report.Connection);
        else
          OnClientConnected(report.Connection);
        break;

      case ReportKind.Received:
        OnReceived(report.Connection, report.Data!);
        break;

      case ReportKind.Disconnected:
        if (IsClient)
          OnHostDisconnected(report.Connection, report.Reason);
        else
          OnClientDisconnected(report.Connection, report.Reason);
        break;

      case ReportKind.Overflowed:
        Drop(report.Connection);
        break;

      case ReportKind.Error:
        Raise(new NetworkErrorEvent(report.Exception!));
        break;
    }
  }

  /// <summary>
  /// Handles a packet, and ends a connection that sends something it should not
  /// </summary>
  private void OnReceived(int connection, byte[] packet)
  {
    _inbox!.Release(connection, packet.Length);
    if (packet.Length == 0)
    {
      Drop(connection);
      return;
    }

    var kind = (PacketKind)packet[0];
    var delivery = (kind & PacketKind.Unreliable) != 0 ? Delivery.Unreliable : Delivery.Reliable;
    kind &= ~PacketKind.Unreliable;

    var valid = IsClient
      ? connection != _hostConnection || OnHostPacket(kind, delivery, packet)
      : OnClientPacket(connection, kind, delivery, packet);
    if (!valid)
      Drop(connection);
  }

  /// <summary>
  /// Turns a message from another computer into its event. One that cannot be read is reported and dropped
  /// </summary>
  /// <param name="sender">Who sent it</param>
  /// <param name="id">The id of its type</param>
  /// <param name="data">What the type wrote</param>
  /// <returns>Will return false if it was dropped</returns>
  private bool RaiseMessage(NetworkPlayer sender, ushort id, ReadOnlyMemory<byte> data)
  {
    if (!_types.TryGetValue(id, out var type))
      return Report($"There is no message with id {id}", sender);
    if (type.Rule == NetworkRule.HostOnly && !sender.IsHost)
      return Report($"Only the host can send {type.Type.Name}", sender);

    try
    {
      Raise(type.Read(new NetworkReader(data), sender));
      return true;
    }
    catch (Exception exception)
    {
      // The game's own code, with data that can be anything
      Raise(new NetworkErrorEvent(exception, sender));
      return false;
    }
  }

  /// <summary>
  /// Tells the game about a message that goes no further
  /// </summary>
  /// <returns>Will return false</returns>
  private bool Report(string problem, NetworkPlayer? player = null)
  {
    Raise(new NetworkErrorEvent(new InvalidDataException(problem), player));
    return false;
  }

  /// <summary>
  /// Ends a connection because of a problem with it
  /// </summary>
  private void Drop(int connection)
  {
    if (IsClient)
    {
      if (connection == _hostConnection)
        End(SessionReason.Error);
      return;
    }

    _pending.Remove(connection);
    _closing.Remove(connection);
    Close(connection, SessionReason.Error);
    if (_clients.TryGetValue(connection, out var player))
      RemovePlayer(player, SessionReason.Error);
  }

  /// <summary>
  /// Closes a connection right away
  /// </summary>
  private void Close(int connection, SessionReason reason)
  {
    _inbox!.Forget(connection);
    _link!.Disconnect(connection, reason);
  }

  /// <summary>
  /// Ends connections that missed something reliable because too much was waiting to be sent. Going on would leave them with a
  /// different game than everyone else
  /// </summary>
  private void CheckStuck(long now)
  {
    if (IsClient)
    {
      // It can also be that the connection is gone and the link did not say so yet, which is no reason to give up
      if (State == NetworkState.Joined && _stuck.Count > 0 && now >= _stuckDeadline)
        End(SessionReason.Error);
      return;
    }

    // Telling the others that someone left can add more
    while (_stuck.Count > 0)
    {
      var connection = _stuck.First();
      Drop(connection);
      _stuck.Remove(connection);
    }
  }

  /// <summary>
  /// Sends a packet, remembering connections that could not take a reliable one
  /// </summary>
  /// <returns>Will return false if it was not sent</returns>
  private bool Send(int connection, ReadOnlySpan<byte> packet, Delivery delivery)
  {
    // Nothing more after the one it missed, so what it did get is at least in order
    if (_stuck.Contains(connection))
      return false;
    if (_link!.Send(connection, packet, delivery))
      return true;
    if (delivery == Delivery.Reliable)
    {
      _stuck.Add(connection);
      _stuckDeadline = After(GoodbyeTimeout);
    }
    return false;
  }

  /// <summary>
  /// The session is over without the local player leaving it
  /// </summary>
  private void End(SessionReason reason)
  {
    var began = State is NetworkState.Hosting or NetworkState.Joined or NetworkState.ChangingHost;
    _link!.Dispose();
    Reset();
    if (_isHandingOver)
      return; // The game already left
    if (began)
      _events.Add(new PeerEndedEvent(reason));
    else
      _events.Add(new PeerFailedEvent(reason));
  }

  /// <summary>
  /// Goes back to being offline. The link has to be disposed before
  /// </summary>
  private void Reset()
  {
    State = NetworkState.Offline;
    Address = null;
    IsJoinable = true;
    LocalPlayer = HostPlayer = new NetworkPlayer(0, _playerName, true, true);
    _players = [LocalPlayer];
    _link = null;
    _inbox = null;
  }

  /// <summary>
  /// Tells every connection that this side is done
  /// </summary>
  /// <param name="connections">The connections to tell, those that already had a goodbye are added</param>
  /// <param name="reason">Why</param>
  /// <param name="deadline">When to stop waiting for the answers</param>
  /// <returns>Will return what waits for the answers, null when nobody has to answer</returns>
  private LeavingLink? SayGoodbyeToAll(HashSet<int> connections, SessionReason reason, long deadline)
  {
    connections.UnionWith(_pending.Keys);
    connections.RemoveWhere(x => !_link!.Send(x, Goodbye(reason), Delivery.Reliable));
    connections.UnionWith(_closing.Keys);
    if (connections.Count > 0)
      return new LeavingLink(_link!, _inbox!, connections, deadline, reason);
    _link!.Dispose();
    return null;
  }

  /// <summary>
  /// Queues an event. Leaving the session drops it
  /// </summary>
  private void Raise(object evt)
  {
    if (!_isHandingOver) // The game already left
      _events.Add(evt, this);
  }

  /// <summary>
  /// Changes who is in the session
  /// </summary>
  private void SetPlayers(NetworkPlayer[] players)
  {
    _players = players;
    LocalPlayer = players.First(x => x.IsLocal);
    HostPlayer = players.First(x => x.IsHost);
  }

  /// <summary>
  /// Starts a packet that carries a message
  /// </summary>
  private PacketWriter StartMessage(PacketKind kind, Delivery delivery)
    => _writer.Start(delivery == Delivery.Unreliable ? kind | PacketKind.Unreliable : kind);

  /// <summary>
  /// Builds a goodbye
  /// </summary>
  private ReadOnlySpan<byte> Goodbye(SessionReason reason) => _writer.Start(PacketKind.Goodbye).Byte((byte)reason).Packet;

  /// <summary>
  /// If a message from another computer has an allowed size
  /// </summary>
  private static bool IsAllowed(int size, Delivery delivery)
    => size <= (delivery == Delivery.Reliable ? NetworkLimits.MaxReliableSize : NetworkLimits.MaxUnreliableSize);

  /// <summary>
  /// Finds a player by id
  /// </summary>
  private NetworkPlayer? FindPlayer(int id)
  {
    foreach (var player in _players)
      if (player.Id == id)
        return player;
    return null;
  }

  /// <summary>
  /// The timestamp a while from now
  /// </summary>
  private long After(TimeSpan time) => _time.GetTimestamp() + Ticks(time);

  /// <summary>
  /// A time in the units of the timestamps
  /// </summary>
  private long Ticks(TimeSpan time) => (long)(time.TotalSeconds * _time.TimestampFrequency);
}
