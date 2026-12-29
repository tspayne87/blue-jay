using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Networking;
using BlueJay.Shared.Games.Zones.Messages;

namespace BlueJay.Shared.Games.Zones.EventListeners
{
  /// <summary>
  /// Goes back to the lobby, where everyone has to be ready again
  /// </summary>
  public class MatchEndedListener : EventListener<NetworkMessage<MatchEnded>>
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
    public MatchEndedListener(ZoneMatch match, INetworkPeer peer, IEventQueue queue)
    {
      _match = match;
      _peer = peer;
      _queue = queue;
    }

    /// <inheritdoc />
    public override void Process(IEvent<NetworkMessage<MatchEnded>> evt)
    {
      if (!_match.IsRunning)
        return;
      _match.Clear();
      _peer.SetReady(false);
      _queue.DispatchEventNow(new MatchChangedEvent());
    }
  }
}
