using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Core.Container;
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

    /// <summary>
    /// If the element was active the last time layout looked at it, used to notice elements being shown or hidden
    /// </summary>
    public bool WasActive { get; set; }

    /// <summary>
    /// The cached nine patch background, null when the element has no nine patch
    /// </summary>
    public ITexture2DContainer? Background { get; set; }

    /// <summary>
    /// The nine patch the cached background was drawn from
    /// </summary>
    public NinePatch? BackgroundNinePatch { get; set; }

    /// <summary>
    /// The size the cached background was drawn at
    /// </summary>
    public Point BackgroundSize { get; set; }

    /// <summary>
    /// Disposes the cached background texture
    /// </summary>
    public void DisposeBackground()
    {
      Background?.Dispose();
      Background = null;
      BackgroundNinePatch = null;
      BackgroundSize = Point.Zero;
    }
  }
}
