using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Networking.Events;

namespace BlueJay.Shared.Games.Zones.EventListeners
{
  /// <summary>
  /// Tells the player why hosting or joining did not work
  /// </summary>
  public class PeerFailedListener : EventListener<PeerFailedEvent>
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
    public PeerFailedListener(ZoneMatch match, IEventQueue queue)
    {
      _match = match;
      _queue = queue;
    }

    /// <inheritdoc />
    public override void Process(IEvent<PeerFailedEvent> evt)
    {
      _match.Notice = $"That did not work: {evt.Data.Reason}";
      _queue.DispatchEventNow(new MatchChangedEvent());
    }
  }
}
