using System.Diagnostics;
using BlueJay.Events.Interfaces;
using BlueJay.Networking.Connectors;
using BlueJay.Networking.Events;
using BlueJay.Networking.Internal;

namespace BlueJay.Networking;

/// <summary>
/// The rules of the network, the same for every connector. Inject <see cref="INetworkPeer"/> to use it
/// </summary>
/// <remarks>
/// Links report from any thread into an inbox. <see cref="Update"/> takes one report at a time on the game thread, handles it, passes
/// it on if this is the host, and dispatches the events about it before it takes the next. So the host and its clients all see
/// messages, and players joining and leaving, in the same order.
/// </remarks>
public sealed partial class NetworkPeer : INetworkPeer, IDisposable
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
  /// The most characters in the game id and in the game version
  /// </summary>
  private const int MaxGameTextLength = 128;

  /// <summary>
  /// The most connections that may be waiting to say hello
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
  private static readonly TimeSpan GoodbyeTimeout = TimeSpan.FromSeconds(1);

  /// <summary>
  /// The game's settings
  /// </summary>
  private readonly NetworkOptions _options;

  /// <summary>
  /// The ways to reach other players, in the order they were registered
  /// </summary>
  private readonly INetworkConnector[] _connectors;

  /// <summary>
  /// The clock for timeouts
  /// </summary>
  private readonly TimeProvider _time;

  /// <summary>
  /// Builds the packets
  /// </summary>
  private readonly PacketWriter _writer = new();

  /// <summary>
  /// Holds a message while it is put in a packet
  /// </summary>
  private readonly NetworkWriter _message = new();

  /// <summary>
  /// The types of messages by their id
  /// </summary>
  private readonly Dictionary<ushort, NetworkMessageType> _types = new();

  /// <summary>
  /// The events to dispatch, in order. The inbox says which session they belong to, null when they stay even if that is left
  /// </summary>
  private readonly Queue<(object Event, NetworkInbox? Inbox)> _events = new();

  /// <summary>
  /// Everyone in the session. Replaced when it changes, so a loop over it can kick players
  /// </summary>
  private NetworkPlayer[] _players;

  /// <summary>
  /// The connections of this session, null when offline
  /// </summary>
  private INetworkLink? _link;

  /// <summary>
  /// What the link reports to. Each session has its own, so it also tells which session an event belongs to
  /// </summary>
  private NetworkInbox? _inbox;

  /// <summary>
  /// The previous session's link while its goodbye is on its way
  /// </summary>
  private LeavingLink? _leaving;

  /// <summary>
  /// The connector of this session
  /// </summary>
  private string _connector = string.Empty;

  /// <summary>
  /// If this was disposed
  /// </summary>
  private bool _disposed;

  /// <summary>
  /// The local player's name for the next session
  /// </summary>
  private string _playerName = CleanName(string.Empty);

  /// <inheritdoc />
  public NetworkState State { get; private set; }

  /// <inheritdoc />
  public bool IsHost => State != NetworkState.Joining && LocalPlayer.IsHost;

  /// <inheritdoc />
  public IReadOnlyList<NetworkPlayer> Players => _players;

  /// <inheritdoc />
  public NetworkPlayer LocalPlayer { get; private set; }

  /// <inheritdoc />
  public NetworkPlayer HostPlayer { get; private set; }

  /// <inheritdoc />
  public NetworkAddress? Address { get; private set; }

  /// <inheritdoc />
  public string PlayerName
  {
    get => _playerName;
    set
    {
      _playerName = CleanName(value ?? string.Empty);
      if (State == NetworkState.Offline)
        LocalPlayer.Name = _playerName;
    }
  }

  /// <inheritdoc />
  public bool IsJoinable { get; private set; } = true;

  /// <inheritdoc />
  public bool IsReceiving { get; set; } = true;

  /// <summary>
  /// Constructor to inject the settings, the connectors and the messages
  /// </summary>
  /// <param name="options">The game's settings</param>
  /// <param name="connectors">The ways to reach other players</param>
  /// <param name="types">The types of messages</param>
  /// <param name="time">The clock for timeouts</param>
  public NetworkPeer(
    NetworkOptions options, IEnumerable<INetworkConnector> connectors, IEnumerable<NetworkMessageType> types, TimeProvider time)
  {
    if (string.IsNullOrEmpty(options.GameId) || options.GameId.Length > MaxGameTextLength)
      throw new ArgumentException($"The game id needs 1 to {MaxGameTextLength} characters", nameof(options));
    if (options.GameVersion.Length > MaxGameTextLength)
      throw new ArgumentException($"The game version can have up to {MaxGameTextLength} characters", nameof(options));
    if (options.MaxWaitingBytes <= 0)
      throw new ArgumentException("The bytes that may wait have to be more than 0", nameof(options));

    _options = options;
    _connectors = connectors.ToArray();
    _time = time;

    var twice = _connectors.GroupBy(x => x.Name).FirstOrDefault(x => x.Count() > 1);
    if (twice != null)
      throw new ArgumentException($"There is more than one connector named '{twice.Key}'", nameof(connectors));

    foreach (var type in types)
    {
      if (_types.Values.Any(x => x.Type == type.Type))
        throw new ArgumentException($"The message {type.Type.Name} is registered twice", nameof(types));
      if (!_types.TryAdd(type.Id, type))
        throw new ArgumentException($"The messages {_types[type.Id].Type.Name} and {type.Type.Name} have the same id {type.Id}", nameof(types));
    }

    LocalPlayer = HostPlayer = new NetworkPlayer(0, _playerName, true, true);
    _players = [LocalPlayer];
  }

  /// <inheritdoc />
  public bool Host(HostOptions options)
  {
    ArgumentNullException.ThrowIfNull(options);
    ArgumentOutOfRangeException.ThrowIfLessThan(options.MaxPlayers, 1);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(options.MaxPlayers, NetworkLimits.MaxPlayers);

    var connector = _connectors.FirstOrDefault(x => x.IsAvailable && (options.Connector == null || x.Name == options.Connector));
    if (connector == null || !Open(connector, inbox => connector.Host(options, inbox)))
      return false;

    _maxPlayers = options.MaxPlayers;
    _nextId = 1;
    LocalPlayer.IsReady = false;
    State = NetworkState.Starting;
    return true;
  }

  /// <inheritdoc />
  public bool Join(NetworkAddress address)
  {
    var connector = _connectors.FirstOrDefault(x => x.IsAvailable && x.Name == address.Connector);
    if (connector == null || !Open(connector, inbox => connector.Join(address.Value, inbox)))
      return false;

    Address = address;
    _joinDeadline = After(ConnectTimeout);
    State = NetworkState.Joining;
    return true;
  }

  /// <inheritdoc />
  public void Leave()
  {
    if (_link == null || _inbox == null)
      return;

    // What is waiting from this session is about something the game just left
    for (var count = _events.Count; count > 0; --count)
      if (_events.Dequeue() is var waiting && waiting.Inbox != _inbox)
        _events.Enqueue(waiting);

    var reason = State == NetworkState.Hosting ? SessionReason.HostLeft : SessionReason.Left;
    var told = new HashSet<int>(_closing.Keys);
    if (State == NetworkState.Joined)
      told.Add(_hostConnection);
    told.UnionWith(_clients.Keys);
    told.UnionWith(_pending.Keys);
    told.RemoveWhere(x => !_closing.ContainsKey(x) && !_link.Send(x, Goodbye(reason), Delivery.Reliable));

    if (told.Count > 0)
      _leaving = new LeavingLink(_link, _inbox, told, After(GoodbyeTimeout), reason);
    else
      _link.Dispose();

    Reset();
    Raise(new PeerEndedEvent(SessionReason.Left));
  }

  /// <inheritdoc />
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
      SendToHost(_writer.Start(PacketKind.Ready).Byte(ready ? (byte)1 : (byte)0).Packet, Delivery.Reliable);
    return true;
  }

  /// <inheritdoc />
  public bool Kick(NetworkPlayer player)
  {
    ArgumentNullException.ThrowIfNull(player);
    if (State != NetworkState.Hosting || player.IsHost || FindPlayer(player.Id) != player)
      return false;

    SayGoodbye(player.Connection, SessionReason.Kicked);
    RemoveClient(player, SessionReason.Kicked);
    return true;
  }

  /// <inheritdoc />
  public bool SetJoinable(bool joinable)
  {
    if (State != NetworkState.Hosting)
      return false;
    if (IsJoinable != joinable)
    {
      IsJoinable = joinable;
      _link!.SetJoinable(joinable);
    }
    return true;
  }

  /// <inheritdoc />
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
  /// Sends the messages a view dispatches from now on
  /// </summary>
  /// <param name="queue">The view's event queue</param>
  internal void Listen(IEventQueue queue)
  {
    foreach (var type in _types.Values)
      type.Listen(queue, this);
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

    var player = message.Receiver == MessageReceiver.Host ? HostPlayer : message.Player;
    if (player != null && FindPlayer(player.Id) != player)
      return false; // They left

    // Nobody to send it to, but who gets it here has to be the same as in a session
    if (State is NetworkState.Hosting or NetworkState.Joined && player != LocalPlayer)
    {
      _message.Clear();
      message.Data.Write(_message);
      var limit = type.Delivery == Delivery.Reliable ? NetworkLimits.MaxReliableSize : NetworkLimits.MaxUnreliableSize;
      if (_message.Length > limit)
        return Report($"{type.Type.Name} has {_message.Length} bytes, the most is {limit}");

      if (State == NetworkState.Hosting)
        SendMessage(LocalPlayer, player, type.Id, _message.Written, type.Delivery);
      else
        SendMessageToHost(player, type.Id, _message.Written, type.Delivery);
    }
    return player == null || player == LocalPlayer;
  }

  /// <summary>
  /// Handles everything that came in, dispatching the events about it
  /// </summary>
  /// <param name="queue">The event queue of the view that is running</param>
  internal void Update(IEventQueue queue)
  {
    if (_leaving?.Update(_time.GetTimestamp()) == true)
      FinishLeaving();

    _link?.Update();
    Dispatch(queue);

    // Only what is waiting now, so a flood cannot hold up the frame
    if (_inbox is { } inbox)
      for (var count = inbox.Count; count > 0 && IsReceiving && _inbox == inbox && inbox.TryTake(out var report); --count)
      {
        Handle(report);
        Dispatch(queue);
      }

    // Not while something is waiting, as it can be the answer, or say why a connection is gone
    if (!IsReceiving)
      return;
    CheckTimeouts();
    CheckStuck();
    Dispatch(queue);
  }

  /// <summary>
  /// Leaves the session, giving the last messages about a second to arrive
  /// </summary>
  public void Dispose()
  {
    if (_disposed)
      return;
    _disposed = true;

    Leave();
    var clock = Stopwatch.StartNew();
    while (_leaving != null && !_leaving.Update(_time.GetTimestamp()) && clock.Elapsed < GoodbyeTimeout)
      Thread.Sleep(5);
    FinishLeaving();
    _events.Clear();
  }

  /// <summary>
  /// Dispatches the events that are waiting, for as long as <see cref="IsReceiving"/> is on
  /// </summary>
  private void Dispatch(IEventQueue queue)
  {
    while (IsReceiving && _events.TryDequeue(out var waiting))
      queue.DispatchEventNow(waiting.Event);
  }

  /// <summary>
  /// Opens a link for a new session
  /// </summary>
  private bool Open(INetworkConnector connector, Func<NetworkInbox, INetworkLink?> open)
  {
    if (_disposed || State != NetworkState.Offline)
      return false;

    // The old link may use the same port
    FinishLeaving();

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
      case ReportKind.Started when State == NetworkState.Starting:
        Address = new NetworkAddress(_connector, report.Address!);
        State = NetworkState.Hosting;
        Raise(new PeerStartedEvent(LocalPlayer));
        break;

      case ReportKind.Failed:
        End(report.Reason);
        break;

      case ReportKind.Connected:
        if (State == NetworkState.Joining)
          OnHostConnected(report.Connection);
        else
          OnClientConnected(report.Connection);
        break;

      case ReportKind.Received:
        OnReceived(report.Connection, report.Data!);
        break;

      case ReportKind.Disconnected:
        if (State is NetworkState.Joining or NetworkState.Joined)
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

    var valid = State is NetworkState.Joining or NetworkState.Joined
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
    if (State is NetworkState.Joining or NetworkState.Joined)
    {
      if (connection == _hostConnection)
        End(SessionReason.Error);
      return;
    }

    _pending.Remove(connection);
    _closing.Remove(connection);
    Close(connection, SessionReason.Error);
    if (_clients.TryGetValue(connection, out var player))
      RemoveClient(player, SessionReason.Error);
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
  /// Ends connections that took too long
  /// </summary>
  private void CheckTimeouts()
  {
    var now = _time.GetTimestamp();
    if (State == NetworkState.Joining && now >= _joinDeadline)
      End(SessionReason.TimedOut);

    // Removing from a dictionary while walking it is allowed
    foreach (var (connection, deadline) in _pending)
      if (now >= deadline)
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
  }

  /// <summary>
  /// Ends connections that missed something reliable because too much was waiting to be sent. Going on would leave them with a
  /// different game than everyone else
  /// </summary>
  private void CheckStuck()
  {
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
  private void Send(int connection, ReadOnlySpan<byte> packet, Delivery delivery)
  {
    // Nothing more after the one it missed, so what it did get is at least in order
    if (!_stuck.Contains(connection) && !_link!.Send(connection, packet, delivery) && delivery == Delivery.Reliable)
      _stuck.Add(connection);
  }

  /// <summary>
  /// The session is over without the local player leaving it
  /// </summary>
  private void End(SessionReason reason)
  {
    var began = State is NetworkState.Hosting or NetworkState.Joined;
    _link!.Dispose();
    Reset();
    if (began)
      Raise(new PeerEndedEvent(reason));
    else
      Raise(new PeerFailedEvent(reason));
  }

  /// <summary>
  /// Goes back to being offline. The link has to be disposed or handed over before
  /// </summary>
  private void Reset()
  {
    State = NetworkState.Offline;
    Address = null;
    IsJoinable = true;
    LocalPlayer = HostPlayer = new NetworkPlayer(0, PlayerName, true, true);
    _players = [LocalPlayer];
    _pending.Clear();
    _closing.Clear();
    _clients.Clear();
    _stuck.Clear();
    _hostConnection = 0;
    _link = null;
    _inbox = null;
  }

  /// <summary>
  /// Stops waiting for the previous session's goodbye
  /// </summary>
  private void FinishLeaving()
  {
    _leaving?.Dispose();
    _leaving = null;
  }

  /// <summary>
  /// Queues an event. It belongs to the current session, so leaving drops it. Once the session is over it belongs to none
  /// </summary>
  private void Raise(object evt) => _events.Enqueue((evt, _inbox));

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
  private long After(TimeSpan time) => _time.GetTimestamp() + (long)(time.TotalSeconds * _time.TimestampFrequency);

  /// <summary>
  /// Makes a name safe to show on one line
  /// </summary>
  private static string CleanName(string name)
  {
    var clean = string.Concat(name.Where(x => !char.IsControl(x))).Trim();
    if (clean.Length > NetworkLimits.MaxNameLength)
    {
      // Not between the two halves of an emoji
      var length = NetworkLimits.MaxNameLength;
      if (char.IsHighSurrogate(clean[length - 1]))
        --length;
      clean = clean[..length].Trim();
    }
    return clean.Length == 0 ? "Player" : clean;
  }
}
