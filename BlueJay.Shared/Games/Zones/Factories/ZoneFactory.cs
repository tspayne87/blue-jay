using BlueJay.Common.Addons;
using BlueJay.Component.System;
using BlueJay.Component.System.Interfaces;
using BlueJay.Shared.Games.Zones.Addons;
using Microsoft.Xna.Framework;

namespace BlueJay.Shared.Games.Zones.Factories
{
  /// <summary>
  /// Creates the cells of the grid
  /// </summary>
  public static class ZoneFactory
  {
    /// <summary>
    /// The layer of the cells
    /// </summary>
    public const string Layer = "Zones";

    /// <summary>
    /// Adds an entity for every cell. They get their place on the screen from the viewport
    /// </summary>
    /// <param name="entities">The entities of the view</param>
    public static void AddZoneGrid(this IEntityCollection entities)
    {
      for (byte cell = 0; cell < ZoneMatch.Size * ZoneMatch.Size; ++cell)
      {
        var entity = entities.Add(entities.Create(), Layer);
        entity.Add(new BoundsAddon(Rectangle.Empty));
        entity.Add(new ZoneAddon(cell));
      }
    }
  }
}
