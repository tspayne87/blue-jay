using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Networking.Events;

namespace BlueJay.Shared.Games.Zones.EventListeners
{
  /// <summary>
  /// Goes on without a player who left. Everyone does this at the same point of the match, so the host has nothing to send
  /// </summary>
  public class PlayerLeftListener : EventListener<PlayerLeftEvent>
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
    public PlayerLeftListener(ZoneMatch match, IEventQueue queue)
    {
      _match = match;
      _queue = queue;
    }

    /// <inheritdoc />
    public override void Process(IEvent<PlayerLeftEvent> evt)
    {
      _match.RemovePlayer(evt.Data.Player.Id);
      _queue.DispatchEventNow(new MatchChangedEvent());
    }
  }
}
