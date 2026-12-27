namespace BlueJay.Networking.Events;

/// <summary>
/// Sent when a session that was started or joined is over, and after every <see cref="INetworkPeer.Leave"/>
/// </summary>
/// <param name="reason">Why, <see cref="SessionReason.Left"/> when the local player left</param>
public sealed class PeerEndedEvent(SessionReason reason)
{
  /// <summary>
  /// Why, <see cref="SessionReason.Left"/> when the local player left
  /// </summary>
  public SessionReason Reason { get; } = reason;
}
