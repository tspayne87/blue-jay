namespace BlueJay.Networking.Events;

/// <summary>
/// Sent when the player accepted an invite, or picked a friend to join, while the game runs. Nothing is joined yet: leave the current
/// session if there is one, and call <see cref="INetworkPeer.Join"/>. When the invite started the game it is in
/// <see cref="INetworkDirectory.LaunchAddress"/> instead
/// </summary>
/// <param name="address">Where to join</param>
public sealed class InviteAcceptedEvent(NetworkAddress address)
{
  /// <summary>
  /// Where to join
  /// </summary>
  public NetworkAddress Address { get; } = address;
}
