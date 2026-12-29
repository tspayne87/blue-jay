using BlueJay.Component.System.Interfaces;

namespace BlueJay.Shared.Games.Zones.Addons
{
  /// <summary>
  /// Which cell of the grid an entity is
  /// </summary>
  /// <param name="Cell">The number of the cell</param>
  public readonly record struct ZoneAddon(byte Cell) : IAddon;
}
