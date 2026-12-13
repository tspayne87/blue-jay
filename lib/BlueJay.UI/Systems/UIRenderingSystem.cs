using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Containers;
using BlueJay.UI.Addons;
using BlueJay.UI.Layout;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BlueJay.UI.Systems
{
  /// <summary>
  /// Draws the UI back to front in the layout's draw order: each element's background, then its image or sprite, then its text.
  /// Text is drawn straight from the placement layout worked out, so no element holds a texture for its text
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
      // The draw order is already sorted by z-index and tree order, so draw calls go out in that order. Point sampling keeps
      // scaled texture fonts sharp, everything else is drawn at its own size on whole pixels
      _batch.Begin(samplerState: SamplerState.PointClamp);
      foreach (var entity in _layout.DrawOrder)
      {
        if (!entity.Active)
          continue;

        var position = entity.GetAddon<PositionAddon>().Position;
        var bounds = entity.GetAddon<BoundsAddon>().Bounds;
        var style = entity.GetAddon<StyleAddon>().CurrentStyle;

        // A nine patch is nine stretched draws from its texture, a plain color is a single rectangle. Both come from the
        // current style, so a hover that swaps them needs no layout
        if (bounds.Width > 0 && bounds.Height > 0)
        {
          if (style.NinePatch != null)
            _batch.DrawStretchedNinePatch(style.NinePatch, bounds.Width, bounds.Height, position, Color.White);
          else if (style.BackgroundColor != null)
            _batch.DrawRectangle(bounds.Width, bounds.Height, position, style.BackgroundColor.Value);
        }

        var tc = entity.GetAddon<TextureAddon>();
        if (tc.Texture != null)
        {
          var color = entity.TryGetAddon<ColorAddon>(out var ca) ? ca.Color : Color.White;
          if (entity.TryGetAddon<FrameAddon>(out var fa) && entity.TryGetAddon<SpriteSheetAddon>(out var ssa))
            _batch.DrawFrame(tc.Texture, position, ssa.Rows, ssa.Cols, fa.Frame, color);
          else
            _batch.Draw(tc.Texture, position, color);
        }

        if (entity.TryGetAddon<TextAddon>(out var txt) && txt.DrawText.Length > 0)
        {
          var font = txt.DrawFont;
          if (font.SpriteFont != null)
            _batch.DrawString(font.SpriteFont, txt.DrawText, position + txt.DrawOffset, txt.DrawColor);
          else if (font.TextureFont != null)
            _batch.DrawString(font.TextureFont, txt.DrawText, position + txt.DrawOffset, txt.DrawColor, font.Size);
        }
      }
      _batch.End();
    }
  }
}
