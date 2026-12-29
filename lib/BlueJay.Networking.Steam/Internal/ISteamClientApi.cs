namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// The parts of the Steam client the session uses. Facepunch's classes are static, this lets tests replace them
/// </summary>
internal interface ISteamClientApi
{
  /// <summary>
  /// If the client was started and is still running
  /// </summary>
  bool IsRunning { get; }

  /// <summary>
  /// The signed in user's id
  /// </summary>
  ulong UserId { get; }

  /// <summary>
  /// The signed in user's display name
  /// </summary>
  string UserName { get; }

  /// <summary>
  /// The language picked for the game
  /// </summary>
  string Language { get; }

  /// <summary>
  /// If the client is connected to Steam's servers
  /// </summary>
  bool IsConnected { get; }

  /// <summary>
  /// The overlay opened (true) or closed (false)
  /// </summary>
  event Action<bool>? OverlayChanged;

  /// <summary>
  /// The connection to Steam's servers came (true) or went (false), can repeat the same value
  /// </summary>
  event Action<bool>? ConnectionChanged;

  /// <summary>
  /// The Steam client was closed, nothing on it may be used anymore
  /// </summary>
  event Action? SteamClosed;

  /// <summary>
  /// A callback handler threw
  /// </summary>
  event Action<Exception>? CallbackFailed;

  /// <summary>
  /// A callback that needs nothing from the session arrived, already made into the event to send
  /// </summary>
  event Action<object>? EventReceived;

  /// <summary>
  /// The player accepted an invite to a lobby, or picked a friend in one to join
  /// </summary>
  event Action<ulong>? LobbyRequested;

  /// <summary>
  /// Asks Steam to start the game again when it was not started by Steam
  /// </summary>
  /// <param name="appId">The game's app id</param>
  /// <returns>Will return true if this process should exit</returns>
  bool RestartIfNecessary(uint appId);

  /// <summary>
  /// Connects to Steam, throws when it cannot
  /// </summary>
  /// <param name="appId">The game's app id</param>
  void Start(uint appId);

  /// <summary>
  /// Runs the callbacks that are waiting, on this thread
  /// </summary>
  void RunCallbacks();

  /// <summary>
  /// Disconnects from Steam
  /// </summary>
  void Stop();
}
