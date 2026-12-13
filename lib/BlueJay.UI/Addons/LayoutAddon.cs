using BlueJay.Component.System.Interfaces;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Addons
{
  /// <summary>
  /// Internal state the layout service keeps for each UI element between layouts
  /// </summary>
  internal struct LayoutAddon : IAddon
  {
    /// <summary>
    /// The grid cell layout placed this element in
    /// </summary>
    public Point GridPosition { get; set; }
  }
}
