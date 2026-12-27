namespace BlueJay.Networking.Steam;

/// <summary>
/// The state of the connection to Steam
/// </summary>
public enum SteamStatus
{
  /// <summary>
  /// Connected, the Steam services work
  /// </summary>
  Ready,

  /// <summary>
  /// Steam is starting the game again, so this process should exit without opening a window
  /// </summary>
  RestartRequired,

  /// <summary>
  /// Could not connect, see <see cref="ISteamSession.StatusMessage"/>. The game can go on without Steam
  /// </summary>
  Failed,

  /// <summary>
  /// Was connected, but Steam was closed or the session was disposed
  /// </summary>
  Closed
}
