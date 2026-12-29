using System;
using BlueJay.Common.Addons;
using BlueJay.Common.Events;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Shared.Games.Zones.Addons;
using Microsoft.Xna.Framework;

namespace BlueJay.Shared.Games.Zones.EventListeners
{
  /// <summary>
  /// Fits the grid into the space next to the scores
  /// </summary>
  public class ZoneBoundsListener : EventListener<ViewportChangeEvent>
  {
    /// <summary>
    /// The width of the scores on the left
    /// </summary>
    public const int PanelWidth = 280;

    /// <summary>
    /// The space between and around the cells
    /// </summary>
    private const int Gap = 8;

    /// <summary>
    /// The cells
    /// </summary>
    private readonly IQuery<ZoneAddon, BoundsAddon> _cells;

    /// <summary>
    /// Constructor to inject the cells
    /// </summary>
    /// <param name="cells">The cells</param>
    public ZoneBoundsListener(IQuery<ZoneAddon, BoundsAddon> cells)
    {
      _cells = cells;
    }

    /// <inheritdoc />
    public override void Process(IEvent<ViewportChangeEvent> evt)
    {
      var space = Math.Min(evt.Data.Current.Width - PanelWidth, evt.Data.Current.Height);
      var size = Math.Max((space - Gap * (ZoneMatch.Size + 1)) / ZoneMatch.Size, 1);
      foreach (var entity in _cells)
      {
        var cell = entity.GetAddon<ZoneAddon>().Cell;
        var bounds = entity.GetAddon<BoundsAddon>();
        bounds.Bounds = new Rectangle(
          PanelWidth + Gap + cell % ZoneMatch.Size * (size + Gap), Gap + cell / ZoneMatch.Size * (size + Gap), size, size);
        entity.Update(bounds);
      }
    }
  }
}
