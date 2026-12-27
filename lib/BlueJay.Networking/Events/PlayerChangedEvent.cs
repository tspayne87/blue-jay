namespace BlueJay.Networking.Events;

/// <summary>
/// Sent when a player's <see cref="NetworkPlayer.IsReady"/> changed, the local player's too
/// </summary>
/// <param name="player">The player</param>
public sealed class PlayerChangedEvent(NetworkPlayer player)
{
  /// <summary>
  /// The player
  /// </summary>
  public NetworkPlayer Player { get; } = player;
}
