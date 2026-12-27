namespace BlueJay.Networking.Steam.Events;

/// <summary>
/// Sent when the Steam overlay opens or closes over the game, a good time to pause
/// </summary>
/// <param name="active">If the overlay is open</param>
public sealed class SteamOverlayEvent(bool active)
{
  /// <summary>
  /// If the overlay is open
  /// </summary>
  public bool Active { get; } = active;
}
