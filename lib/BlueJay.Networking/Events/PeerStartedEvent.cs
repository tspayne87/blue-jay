namespace BlueJay.Networking.Events;

/// <summary>
/// Sent when a session was started or joined. <see cref="INetworkPeer.Players"/> has everyone who is in it, only players who come later
/// get a <see cref="PlayerJoinedEvent"/>
/// </summary>
/// <param name="player">The local player, with the id it has in this session</param>
public sealed class PeerStartedEvent(NetworkPlayer player)
{
  /// <summary>
  /// The local player, with the id it has in this session
  /// </summary>
  public NetworkPlayer Player { get; } = player;
}
