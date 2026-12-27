namespace BlueJay.Networking.Steam;

/// <summary>
/// How <see cref="SteamSession.Start"/> connects to Steam
/// </summary>
public sealed class SteamOptions
{
  /// <summary>
  /// The game's app id on Steam. 480 is Valve's test app, for trying things out before having one
  /// </summary>
  public required uint AppId { get; init; }

  /// <summary>
  /// Relaunch the game through Steam when it was started some other way, off by default. Meant for released builds only:
  /// while developing it would close the game and start the installed one instead
  /// </summary>
  public bool RestartThroughSteam { get; init; }
}
