using System.Diagnostics;
using BlueJay.Events.Interfaces;
using BlueJay.Networking.Connectors;
using BlueJay.Networking.Events;
using BlueJay.Networking.Internal;

namespace BlueJay.Networking;

/// <summary>
/// Connects the game to its session, see <see cref="NetworkSession"/> for the rules. Inject <see cref="INetworkPeer"/> to use it
/// </summary>
/// <remarks>
/// <see cref="Update"/> lets the session handle one thing that came in at a time, and dispatches the events about it before the next.
/// So the host and its clients all see messages, and players joining and leaving, in the same order. A session that was left can go on
/// for a moment without the game, to say goodbye or to hand over to the next host.
/// </remarks>
public sealed class NetworkPeer : INetworkPeer, IDisposable
{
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
  /// The types of messages by their id
  /// </summary>
  private readonly Dictionary<ushort, NetworkMessageType> _types = new();

  /// <summary>
  /// The events to dispatch, in order
  /// </summary>
  private readonly NetworkEvents _events = new();

  /// <summary>
  /// The current session. Without one it is a session nobody else can be in, so this is never null
  /// </summary>
  private NetworkSession _session;

  /// <summary>
  /// What is left to do for the previous session
  /// </summary>
  private ILeaving? _leaving;

  /// <summary>
  /// If this was disposed
  /// </summary>
  private bool _disposed;

  /// <summary>
  /// The local player's name for the next session
  /// </summary>
  private string _playerName = NetworkSession.CleanName(string.Empty);

  /// <inheritdoc />
  public NetworkState State => _session.State;

  /// <inheritdoc />
  public bool IsHost => _session.IsHost;

  /// <inheritdoc />
  public IReadOnlyList<NetworkPlayer> Players => _session.Players;

  /// <inheritdoc />
  public NetworkPlayer LocalPlayer => _session.LocalPlayer;

  /// <inheritdoc />
  public NetworkPlayer HostPlayer => _session.HostPlayer;

  /// <inheritdoc />
  public NetworkAddress? Address => _session.Address;

  /// <inheritdoc />
  public string PlayerName
  {
    get => _playerName;
    set
    {
      _playerName = NetworkSession.CleanName(value ?? string.Empty);
      _session.Rename(_playerName);
    }
  }

  /// <inheritdoc />
  public bool IsJoinable => _session.IsJoinable;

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
    if (string.IsNullOrEmpty(options.GameId) || options.GameId.Length > NetworkSession.MaxTextLength)
      throw new ArgumentException($"The game id needs 1 to {NetworkSession.MaxTextLength} characters", nameof(options));
    if (options.GameVersion.Length > NetworkSession.MaxTextLength)
      throw new ArgumentException($"The game version can have up to {NetworkSession.MaxTextLength} characters", nameof(options));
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

    _session = CreateSession();
  }

  /// <inheritdoc />
  public bool Host(HostOptions options)
  {
    ArgumentNullException.ThrowIfNull(options);
    ArgumentOutOfRangeException.ThrowIfLessThan(options.MaxPlayers, 1);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(options.MaxPlayers, NetworkLimits.MaxPlayers);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(options.Name.Length, NetworkSession.MaxTextLength);

    var connector = _connectors.FirstOrDefault(x => x.IsAvailable && (options.Connector == null || x.Name == options.Connector));
    return Open(connector, (session, found) => session.Host(found, options));
  }

  /// <inheritdoc />
  public bool Join(NetworkAddress address)
  {
    var connector = _connectors.FirstOrDefault(x => x.IsAvailable && x.Name == address.Connector);
    return Open(connector, (session, found) => session.Join(found, address));
  }

  /// <inheritdoc />
  public void Leave()
  {
    if (State == NetworkState.Offline)
      return;

    // What is waiting from this session is about something the game just left
    _events.Forget(_session);
    _leaving = _session.Leave();
    _session = CreateSession();
    _events.Add(new PeerEndedEvent(SessionReason.Left));
  }

  /// <inheritdoc />
  public bool SetReady(bool ready) => _session.SetReady(ready);

  /// <inheritdoc />
  public bool Kick(NetworkPlayer player) => _session.Kick(player);

  /// <inheritdoc />
  public bool SetJoinable(bool joinable) => _session.SetJoinable(joinable);

  /// <inheritdoc />
  public int? GetPing(NetworkPlayer player) => _session.GetPing(player);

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
    => _session.OnDispatched(type, message);

  /// <summary>
  /// Handles everything that came in, dispatching the events about it
  /// </summary>
  /// <param name="queue">The event queue of the view that is running</param>
  internal void Update(IEventQueue queue)
  {
    if (_leaving?.Update(_time.GetTimestamp()) == true)
      FinishLeaving();

    // A listener can end this session and even start another
    var session = _session;
    session.UpdateLink();
    Dispatch(queue);

    // Only what is waiting now, so a flood cannot hold up the frame
    for (var count = session.Waiting; count > 0 && IsReceiving && _session == session && session.HandleNext(); --count)
      Dispatch(queue);

    // Not while something is waiting, as it can be the answer, or say why a connection is gone
    if (!IsReceiving)
      return;
    _session.CheckTimeouts();
    Dispatch(queue);
  }

  /// <summary>
  /// Leaves the session, giving the last messages or the next host about a second
  /// </summary>
  public void Dispose()
  {
    if (_disposed)
      return;
    _disposed = true;

    Leave();
    var clock = Stopwatch.StartNew();
    while (_leaving != null && !_leaving.Update(_time.GetTimestamp()) && clock.Elapsed < NetworkSession.HandoverTimeout)
      Thread.Sleep(5);
    FinishLeaving();
    _events.Clear();
  }

  /// <summary>
  /// Starts another session
  /// </summary>
  private bool Open(INetworkConnector? connector, Func<NetworkSession, INetworkConnector, bool> open)
  {
    if (connector == null || _disposed || State != NetworkState.Offline)
      return false;

    // The old link may use the same port
    FinishLeaving();

    var session = CreateSession();
    if (!open(session, connector))
      return false;
    _session = session;
    return true;
  }

  /// <summary>
  /// Creates a session with only the local player in it
  /// </summary>
  private NetworkSession CreateSession() => new(_options, _types, _time, _events, _playerName);

  /// <summary>
  /// Stops waiting for the previous session
  /// </summary>
  private void FinishLeaving()
  {
    _leaving?.Dispose();
    _leaving = null;
  }

  /// <summary>
  /// Dispatches the events that are waiting, for as long as <see cref="IsReceiving"/> is on
  /// </summary>
  private void Dispatch(IEventQueue queue)
  {
    while (IsReceiving && _events.TryDequeue(out var waiting))
      queue.DispatchEventNow(waiting);
  }
}
