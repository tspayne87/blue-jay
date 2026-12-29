using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Networking;
using BlueJay.Networking.Events;

namespace BlueJay.Shared.Games.Zones.EventListeners
{
  /// <summary>
  /// Ends the match with the session
  /// </summary>
  public class PeerEndedListener : EventListener<PeerEndedEvent>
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
    public PeerEndedListener(ZoneMatch match, IEventQueue queue)
    {
      _match = match;
      _queue = queue;
    }

    /// <inheritdoc />
    public override void Process(IEvent<PeerEndedEvent> evt)
    {
      _match.Clear();

      // The player knows that they left, and there can already be something to tell about where they went
      if (evt.Data.Reason != SessionReason.Left)
        _match.Notice = $"The session ended: {evt.Data.Reason}";
      _queue.DispatchEventNow(new MatchChangedEvent());
    }
  }
}
