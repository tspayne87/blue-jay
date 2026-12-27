namespace BlueJay.Networking.Events;

/// <summary>
/// Sent when a session could not be started or joined
/// </summary>
/// <param name="reason">Why</param>
public sealed class PeerFailedEvent(SessionReason reason)
{
  /// <summary>
  /// Why
  /// </summary>
  public SessionReason Reason { get; } = reason;
}
