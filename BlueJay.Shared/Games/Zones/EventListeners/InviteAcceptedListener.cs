using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Networking;
using BlueJay.Networking.Events;

namespace BlueJay.Shared.Games.Zones.EventListeners
{
  /// <summary>
  /// Goes to the session the player was invited to, also in the middle of another match
  /// </summary>
  public class InviteAcceptedListener : EventListener<InviteAcceptedEvent>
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
    public InviteAcceptedListener(ZoneMatch match, INetworkPeer peer, IEventQueue queue)
    {
      _match = match;
      _peer = peer;
      _queue = queue;
    }

    /// <inheritdoc />
    public override void Process(IEvent<InviteAcceptedEvent> evt)
    {
      // Already there
      if (_peer.Address == evt.Data.Address)
        return;

      _peer.Leave();
      _match.Clear();
      _match.Notice = _peer.Join(evt.Data.Address) ? string.Empty : "That invite does not work";
      _queue.DispatchEventNow(new MatchChangedEvent());
    }
  }
}
