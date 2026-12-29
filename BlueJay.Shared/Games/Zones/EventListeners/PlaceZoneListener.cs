using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Networking;
using BlueJay.Shared.Games.Zones.Messages;

namespace BlueJay.Shared.Games.Zones.EventListeners
{
  /// <summary>
  /// Decides if a zone can be placed. Only runs on the host, as the message is sent with <see cref="NetworkMessage.ToHost"/>
  /// </summary>
  public class PlaceZoneListener : EventListener<NetworkMessage<PlaceZone>>
  {
    /// <summary>
    /// The match
    /// </summary>
    private readonly ZoneMatch _match;

    /// <summary>
    /// The queue to answer on
    /// </summary>
    private readonly IEventQueue _queue;

    /// <summary>
    /// Constructor to inject the match and the queue
    /// </summary>
    /// <param name="match">The match</param>
    /// <param name="queue">The queue to answer on</param>
    public PlaceZoneListener(ZoneMatch match, IEventQueue queue)
    {
      _match = match;
      _queue = queue;
    }

    /// <summary>
    /// Answers everyone, or only who asked if it is against the rules
    /// </summary>
    /// <param name="evt">The event that is being processed</param>
    public override void Process(IEvent<NetworkMessage<PlaceZone>> evt)
    {
      var (cell, sender) = (evt.Data.Data.Cell, evt.Data.Sender);
      if (!_match.IsRunning)
        return;

      // Now, so the next request is already checked against this one
      if (_match.IsOver)
        Refuse(sender, "The match is over");
      else if (!_match.IsTurnOf(sender.Id))
        Refuse(sender, "It is not your turn");
      else if (!_match.IsFree(cell))
        Refuse(sender, "That cell is taken");
      else
        _queue.DispatchEventNow(NetworkMessage.ToEveryone(new AddZone(cell, sender.Id)));
    }

    /// <summary>
    /// Tells a player why nothing happened
    /// </summary>
    private void Refuse(NetworkPlayer player, string why)
      => _queue.DispatchEventNow(NetworkMessage.To(player, new ClientMessage(why)));
  }
}
