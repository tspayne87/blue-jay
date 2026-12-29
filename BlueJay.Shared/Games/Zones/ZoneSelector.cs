using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events.Interfaces;
using BlueJay.Networking;
using BlueJay.Shared.Games.Zones.Addons;
using BlueJay.Shared.Games.Zones.Messages;
using Microsoft.Xna.Framework;

namespace BlueJay.Shared.Games.Zones
{
  /// <summary>
  /// Asks the host for the cell the player clicked or touched. The rules are not checked here, only the host decides
  /// </summary>
  public class ZoneSelector
  {
    /// <summary>
    /// The cells
    /// </summary>
    private readonly IQuery<ZoneAddon, BoundsAddon> _cells;

    /// <summary>
    /// The queue of the view
    /// </summary>
    private readonly IEventQueue _queue;

    /// <summary>
    /// Constructor to inject the cells and the queue
    /// </summary>
    /// <param name="cells">The cells</param>
    /// <param name="queue">The queue of the view</param>
    public ZoneSelector(IQuery<ZoneAddon, BoundsAddon> cells, IEventQueue queue)
    {
      _cells = cells;
      _queue = queue;
    }

    /// <summary>
    /// Asks the host for the cell at a position, if there is one
    /// </summary>
    /// <param name="position">The position on the screen</param>
    public void Select(Point position)
    {
      foreach (var entity in _cells)
        if (entity.GetAddon<BoundsAddon>().Bounds.Contains(position))
        {
          _queue.DispatchEvent(NetworkMessage.ToHost(new PlaceZone(entity.GetAddon<ZoneAddon>().Cell)));
          return;
        }
    }
  }
}
