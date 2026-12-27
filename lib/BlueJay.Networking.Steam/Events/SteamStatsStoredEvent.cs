namespace BlueJay.Networking.Steam.Events;

/// <summary>
/// Sent when Steam has handled <see cref="Services.ISteamStats.Store"/>
/// </summary>
/// <param name="error">Steam's name for what went wrong, null when the values were stored</param>
public sealed class SteamStatsStoredEvent(string? error)
{
  /// <summary>
  /// If every value was stored
  /// </summary>
  public bool Success => Error == null;

  /// <summary>
  /// Steam's name for what went wrong, null when the values were stored. "InvalidParam" means a stat broke a limit set on the
  /// Steamworks site, Steam puts those stats back to their old values, so read them again
  /// </summary>
  public string? Error { get; } = error;
}
