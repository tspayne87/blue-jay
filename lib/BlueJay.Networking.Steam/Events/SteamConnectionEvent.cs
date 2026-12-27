namespace BlueJay.Networking.Steam.Events;

/// <summary>
/// Sent when the Steam client connects to Steam's servers or loses them. Most features keep working offline
/// </summary>
/// <param name="connected">If the Steam client is connected</param>
public sealed class SteamConnectionEvent(bool connected)
{
  /// <summary>
  /// If the Steam client is connected
  /// </summary>
  public bool Connected { get; } = connected;
}
