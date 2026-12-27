namespace BlueJay.Networking.Events;

/// <summary>
/// Sent when someone else left the session, after their last messages. Not sent when the whole session ends
/// </summary>
/// <param name="player">Who left</param>
/// <param name="reason">Why</param>
public sealed class PlayerLeftEvent(NetworkPlayer player, SessionReason reason)
{
  /// <summary>
  /// Who left
  /// </summary>
  public NetworkPlayer Player { get; } = player;

  /// <summary>
  /// Why
  /// </summary>
  public SessionReason Reason { get; } = reason;
}
