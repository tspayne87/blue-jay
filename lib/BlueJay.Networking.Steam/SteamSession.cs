using System.Collections.Concurrent;
using BlueJay.Events.Interfaces;
using BlueJay.Networking.Steam.Events;
using BlueJay.Networking.Steam.Internal;

namespace BlueJay.Networking.Steam;

/// <summary>
/// The connection to Steam. Start it in Program.cs before the game is created, and dispose it after the game
/// </summary>
/// <remarks>
/// Steam has to start before the window does, which is too early for the service collection. Pass the session to the game and
/// register it with <see cref="ServiceCollectionExtensions.AddBlueJaySteam"/>. Use it from the game thread only.
/// </remarks>
public sealed class SteamSession : ISteamSession, IDisposable
{
  /// <summary>
  /// The Steam client
  /// </summary>
  private readonly ISteamClientApi _client;

  /// <summary>
  /// Work from other threads, waiting for the game thread
  /// </summary>
  private readonly ConcurrentQueue<Action> _posted = new ConcurrentQueue<Action>();

  /// <summary>
  /// The most events in <see cref="_held"/>. Only a game that never adds <see cref="Systems.SteamSystem"/> gets there
  /// </summary>
  private const int MaxHeld = 256;

  /// <summary>
  /// Events from callbacks that ran without a view, the next view gets them
  /// </summary>
  private readonly Queue<object> _held = new Queue<object>();

  /// <summary>
  /// The queue of the view that is running callbacks, null when there is none
  /// </summary>
  private IEventQueue? _queue;

  /// <inheritdoc />
  public SteamStatus Status { get; private set; }

  /// <inheritdoc />
  public string? StatusMessage { get; private set; }

  /// <inheritdoc />
  public bool IsReady => Status == SteamStatus.Ready;

  /// <inheritdoc />
  public uint AppId { get; }

  /// <inheritdoc />
  public SteamUserId UserId { get; private set; }

  /// <inheritdoc />
  public string UserName => IsReady ? _client.UserName : string.Empty;

  /// <inheritdoc />
  public string Language { get; private set; } = string.Empty;

  /// <inheritdoc />
  public bool IsConnected { get; private set; }

  /// <inheritdoc />
  public bool IsOverlayActive { get; private set; }

  /// <summary>
  /// How many times <see cref="Update"/> ran, to see if someone else already did this frame
  /// </summary>
  internal int Runs { get; private set; }

  /// <summary>
  /// The last lobby the player wanted to join from outside the game, 0 once that was handled
  /// </summary>
  internal ulong RequestedLobby { get; set; }

  /// <summary>
  /// Raised once when a working connection ends, so requests that Steam will never answer can be failed
  /// </summary>
  internal event Action? Closed;

  /// <summary>
  /// Connects to Steam
  /// </summary>
  /// <param name="options">How to connect</param>
  /// <returns>Will return the session, check its <see cref="Status"/> to see if Steam is available</returns>
  /// <exception cref="InvalidOperationException">Steam was already started, there is one connection per process</exception>
  public static SteamSession Start(SteamOptions options)
    => new SteamSession(options, new FacepunchSteamClientApi());

  /// <summary>
  /// Connects to Steam through the given client
  /// </summary>
  /// <param name="options">How to connect</param>
  /// <param name="client">The Steam client</param>
  internal SteamSession(SteamOptions options, ISteamClientApi client)
  {
    ArgumentNullException.ThrowIfNull(options);
    if (options.AppId == 0)
      throw new ArgumentException("Steam needs the game's app id", nameof(options));
    if (client.IsRunning)
      throw new InvalidOperationException("Steam was already started, dispose the first session before starting another");

    _client = client;
    AppId = options.AppId;

    try
    {
      if (options.RestartThroughSteam && client.RestartIfNecessary(options.AppId))
      {
        Status = SteamStatus.RestartRequired;
        StatusMessage = "Steam is starting the game again";
        return;
      }

      client.Start(options.AppId);
      UserId = new SteamUserId(client.UserId);
      Language = client.Language;
      IsConnected = client.IsConnected;
    }
    catch (Exception e)
    {
      // Facepunch throws plain exceptions, and a missing native file throws its own. The game can run without Steam, so
      // neither may stop it
      Status = SteamStatus.Failed;
      StatusMessage = e.Message;
      if (client.IsRunning)
        client.Stop();
      return;
    }

    client.OverlayChanged += OnOverlayChanged;
    client.ConnectionChanged += OnConnectionChanged;
    client.SteamClosed += OnSteamClosed;
    client.CallbackFailed += OnCallbackFailed;
    client.EventReceived += OnEventReceived;
    client.LobbyRequested += OnLobbyRequested;
    Status = SteamStatus.Ready;
  }

  /// <summary>
  /// Runs Steam's callbacks and everything posted from other threads
  /// </summary>
  /// <param name="queue">The event queue of the view that is running, it gets the callbacks as events. Null when a connection needs the
  /// callbacks and there is no such view, the events then wait for one</param>
  internal void Update(IEventQueue? queue)
  {
    ++Runs;
    _queue = queue;
    while (queue != null && _held.TryDequeue(out var held))
      queue.DispatchEvent(held);
    try
    {
      if (IsReady)
        _client.RunCallbacks();

      // Only what is waiting now, so work that posts more work cannot hold up the frame
      for (var count = _posted.Count; count > 0 && _posted.TryDequeue(out var action); --count)
        action();
    }
    finally
    {
      _queue = null;
    }
  }

  /// <summary>
  /// Runs an action on the game thread during the next <see cref="Update"/>, safe to call from any thread
  /// </summary>
  /// <param name="action">The action to run</param>
  internal void Post(Action action) => _posted.Enqueue(action);

  /// <summary>
  /// Disconnects from Steam, safe to call more than once
  /// </summary>
  public void Dispose()
  {
    if (!IsReady)
      return;

    Close("The Steam session was disposed");
    _held.Clear();
    _client.Stop();
  }

  /// <summary>
  /// Ends a working connection: Steam's values are cleared and requests still waiting are failed
  /// </summary>
  /// <param name="message">Why it ended</param>
  private void Close(string message)
  {
    _client.OverlayChanged -= OnOverlayChanged;
    _client.ConnectionChanged -= OnConnectionChanged;
    _client.SteamClosed -= OnSteamClosed;
    _client.CallbackFailed -= OnCallbackFailed;
    _client.EventReceived -= OnEventReceived;
    _client.LobbyRequested -= OnLobbyRequested;

    Status = SteamStatus.Closed;
    StatusMessage = message;

    // The overlay goes with Steam, a game that paused for it has to hear that
    OnOverlayChanged(false);
    OnConnectionChanged(false);
    Closed?.Invoke();
  }

  /// <summary>
  /// The overlay was opened or closed
  /// </summary>
  private void OnOverlayChanged(bool active)
  {
    if (IsOverlayActive == active)
      return;
    IsOverlayActive = active;
    Raise(new SteamOverlayEvent(active));
  }

  /// <summary>
  /// The connection to Steam's servers came or went. Steam repeats itself while it retries, only changes are passed on
  /// </summary>
  private void OnConnectionChanged(bool connected)
  {
    if (IsConnected == connected)
      return;
    IsConnected = connected;
    Raise(new SteamConnectionEvent(connected));
  }

  /// <summary>
  /// The Steam client was closed while the game runs
  /// </summary>
  private void OnSteamClosed()
  {
    Close("Steam was closed");
    Raise(new SteamShutdownEvent());
  }

  /// <summary>
  /// Something threw inside a callback, Facepunch would drop it without a word
  /// </summary>
  private void OnCallbackFailed(Exception exception)
    => Raise(new SteamErrorEvent(exception));

  /// <summary>
  /// A callback the session only passes on, listeners are found by the event's own type
  /// </summary>
  private void OnEventReceived(object evt) => Raise(evt);

  /// <summary>
  /// The player wants to join a lobby. Kept until the network asks, as there may be nothing yet that can join
  /// </summary>
  private void OnLobbyRequested(ulong lobby) => RequestedLobby = lobby;

  /// <summary>
  /// Sends an event to the view that is running, or keeps it for the next one
  /// </summary>
  private void Raise(object evt)
  {
    if (_queue != null)
      _queue.DispatchEvent(evt);
    else if (_held.Count < MaxHeld)
      _held.Enqueue(evt);
  }
}
