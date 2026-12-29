using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Networking;
using BlueJay.Shared.Games.Zones.Messages;

namespace BlueJay.Shared.Games.Zones.EventListeners
{
  /// <summary>
  /// Takes over the whole match from the host
  /// </summary>
  public class MatchStateListener : EventListener<NetworkMessage<MatchState>>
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
    public MatchStateListener(ZoneMatch match, IEventQueue queue)
    {
      _match = match;
      _queue = queue;
    }

    /// <inheritdoc />
    public override void Process(IEvent<NetworkMessage<MatchState>> evt)
    {
      _match.Load(evt.Data.Data);
      _queue.DispatchEventNow(new MatchChangedEvent());
    }
  }
}
