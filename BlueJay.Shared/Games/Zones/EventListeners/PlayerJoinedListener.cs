using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Networking;
using BlueJay.Shared.Games.Zones.Messages;
using BlueJay.Networking.Events;

namespace BlueJay.Shared.Games.Zones.EventListeners
{
  /// <summary>
  /// Gives someone who joins during the match a seat
  /// </summary>
  public class PlayerJoinedListener : EventListener<PlayerJoinedEvent>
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
    public PlayerJoinedListener(ZoneMatch match, INetworkPeer peer, IEventQueue queue)
    {
      _match = match;
      _peer = peer;
      _queue = queue;
    }

    /// <inheritdoc />
    public override void Process(IEvent<PlayerJoinedEvent> evt)
    {
      if (!_match.IsRunning)
        return;
      _match.AddPlayer(evt.Data.Player.Id, evt.Data.Player.Name);

      // They missed everything so far. Now, or a newer change could overtake it
      if (_peer.IsHost)
        _queue.DispatchEventNow(NetworkMessage.To(evt.Data.Player, _match.GetState()));
      _queue.DispatchEventNow(new MatchChangedEvent());
    }
  }
}
