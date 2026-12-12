using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Containers;
using BlueJay.UI.Addons;
using BlueJay.UI.Layout;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Systems
{
  /// <summary>
  /// Draws the UI back to front in the layout's draw order: each element's background, then its texture (text, image or sprite)
  /// </summary>
  internal class UIRenderingSystem : IDrawSystem
  {
    /// <summary>
    /// The sprite batch to draw to the screen
    /// </summary>
    private readonly ISpriteBatchContainer _batch;

    /// <summary>
    /// The layout service that holds the draw order
    /// </summary>
    private readonly UILayoutService _layout;

    /// <summary>
    /// Constructor to build out the rendering system
    /// </summary>
    /// <param name="batch">The sprite batch to draw to the screen</param>
    /// <param name="layout">The layout service that holds the draw order</param>
    public UIRenderingSystem(ISpriteBatchContainer batch, UILayoutService layout)
    {
      _batch = batch;
      _layout = layout;
    }

    /// <inheritdoc />
    public void OnDraw()
    {
      // The draw order is already sorted by z-index and tree order, so draw calls go out in that order
      _batch.Begin();
      foreach (var entity in _layout.DrawOrder)
      {
        if (!entity.Active)
          continue;

        var position = entity.GetAddon<PositionAddon>().Position;
        var bounds = entity.GetAddon<BoundsAddon>().Bounds;
        var style = entity.GetAddon<StyleAddon>().CurrentStyle;

        // Nine patches are cached as a texture since they take many draw calls, plain colors are a single rectangle
        if (entity.TryGetAddon<LayoutAddon>(out var la) && la.Background != null)
          _batch.Draw(la.Background, position, Color.White);
        else if (style.NinePatch == null && style.BackgroundColor != null && bounds.Width > 0 && bounds.Height > 0)
          _batch.DrawRectangle(bounds.Width, bounds.Height, position, style.BackgroundColor.Value);

        var tc = entity.GetAddon<TextureAddon>();
        if (tc.Texture != null)
        {
          var color = entity.TryGetAddon<ColorAddon>(out var ca) ? ca.Color : Color.White;
          if (entity.TryGetAddon<FrameAddon>(out var fa) && entity.TryGetAddon<SpriteSheetAddon>(out var ssa))
            _batch.DrawFrame(tc.Texture, position, ssa.Rows, ssa.Cols, fa.Frame, color);
          else
            _batch.Draw(tc.Texture, position, color);
        }
      }
      _batch.End();
    }
  }
}
