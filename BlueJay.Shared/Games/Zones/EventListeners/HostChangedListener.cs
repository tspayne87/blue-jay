using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Networking;
using BlueJay.Shared.Games.Zones.Messages;
using BlueJay.Networking.Events;

namespace BlueJay.Shared.Games.Zones.EventListeners
{
  /// <summary>
  /// Sends the match to everyone when this player became the host. If the old host vanished, its last messages may have reached only some
  /// </summary>
  public class HostChangedListener : EventListener<HostChangedEvent>
  {
    /// <summary>
    /// The match
    /// </summary>
    private readonly ZoneMatch _match;

    /// <summary>
    /// This player's side of the network
    /// </summary>
    private readonly INetworkPeer _peer;

    /// <summary>
    /// The queue of the view
    /// </summary>
    private readonly IEventQueue _queue;

    /// <summary>
    /// Constructor to inject the match, the network and the queue
    /// </summary>
    /// <param name="match">The match</param>
    /// <param name="peer">This player's side of the network</param>
    /// <param name="queue">The queue of the view</param>
    public HostChangedListener(ZoneMatch match, INetworkPeer peer, IEventQueue queue)
    {
      _match = match;
      _peer = peer;
      _queue = queue;
    }

    /// <inheritdoc />
    public override void Process(IEvent<HostChangedEvent> evt)
    {
      if (!_peer.IsHost)
        return;
      if (_match.IsRunning)
        _queue.DispatchEventNow(NetworkMessage.ToEveryone(_match.GetState()));
      else
        _queue.DispatchEventNow(NetworkMessage.ToEveryone(new MatchEnded()));
    }
  }
}
