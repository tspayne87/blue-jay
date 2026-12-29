using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Networking;
using BlueJay.Shared.Games.Zones.Messages;

namespace BlueJay.Shared.Games.Zones.EventListeners
{
  /// <summary>
  /// Places a zone the host allowed, for every player
  /// </summary>
  public class AddZoneListener : EventListener<NetworkMessage<AddZone>>
  {
    /// <summary>
    /// The match
    /// </summary>
    private readonly ZoneMatch _match;

    /// <summary>
    /// The queue of the view
    /// </summary>
    private readonly IEventQueue _queue;

    /// <summary>
    /// Constructor to inject the match and the queue
    /// </summary>
    /// <param name="match">The match</param>
    /// <param name="queue">The queue of the view</param>
    public AddZoneListener(ZoneMatch match, IEventQueue queue)
    {
      _match = match;
      _queue = queue;
    }

    /// <inheritdoc />
    public override void Process(IEvent<NetworkMessage<AddZone>> evt)
    {
      _match.Place(evt.Data.Data.PlayerId, evt.Data.Data.Cell);
      _queue.DispatchEventNow(new MatchChangedEvent());
    }
  }
}
