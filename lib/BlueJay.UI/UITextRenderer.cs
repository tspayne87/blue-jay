using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Core.Containers;
using BlueJay.UI.Addons;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BlueJay.UI
{
  /// <summary>
  /// Shared helper that turns the text on a text entity into a texture, used both by layout and by hover style changes
  /// </summary>
  internal static class UITextRenderer
  {
    /// <summary>
    /// Fits the text into the given width and stores the result on the text addon
    /// </summary>
    /// <param name="entity">The text entity we are fitting the text for</param>
    /// <param name="txt">The text addon of the entity, its render text will be updated</param>
    /// <param name="width">The width the text needs to fit into</param>
    /// <param name="fonts">The font collection used to measure the text</param>
    /// <returns>Will return the measured size of the fitted text</returns>
    public static Vector2 Fit(IEntity entity, ref TextAddon txt, int width, IFontCollection fonts)
    {
      txt.RenderText = string.IsNullOrEmpty(txt.Text) ? string.Empty : entity.FitString(txt.Text.Trim(), width, fonts);
      return txt.RenderText.Length == 0 ? Vector2.Zero : entity.MeasureString(txt.RenderText, fonts);
    }

    /// <summary>
    /// Renders the already fitted text into a new texture, disposing the previous texture
    /// </summary>
    /// <param name="graphics">The graphics device used to create the render target</param>
    /// <param name="batch">The sprite batch used to draw the text</param>
    /// <param name="fonts">The font collection used to draw the text</param>
    /// <param name="entity">The text entity being rendered</param>
    /// <param name="txt">The text addon of the entity, its render color will be updated</param>
    /// <param name="ta">The texture addon of the entity, its texture will be replaced</param>
    /// <param name="width">The width of the texture</param>
    /// <param name="height">The height of the texture</param>
    public static void Render(GraphicsDevice graphics, ISpriteBatchContainer batch, IFontCollection fonts, IEntity entity, ref TextAddon txt, ref TextureAddon ta, int width, int height)
    {
      ta.Texture?.Dispose();
      ta.Texture = null;

      var color = entity.GetStyle(x => x.TextColor) ?? Color.Black;
      txt.RenderColor = color;

      if (string.IsNullOrEmpty(txt.RenderText) || width <= 0 || height <= 0)
        return;

      var size = entity.MeasureString(txt.RenderText, fonts);
      var pos = Vector2.Zero;
      switch (entity.GetStyle(x => x.TextAlign) ?? TextAlign.Center)
      {
        case TextAlign.Center:
          pos.X = (width - size.X) / 2;
          break;
        case TextAlign.Right:
          pos.X = width - size.X;
          break;
      }

      // Generate texture and add it to the texture addon so it can be rendered to the screen
      var target = new RenderTarget2D(graphics, width, height);
      graphics.SetRenderTarget(target);
      graphics.Clear(Color.Transparent);
      batch.Begin(samplerState: SamplerState.PointClamp);

      if (entity.TryGetStyle(x => x.Font, out var font) && font != null)
        batch.DrawString(fonts.SpriteFonts[font], txt.RenderText, pos, color);
      else if (entity.TryGetStyle(x => x.TextureFont, out var textureFont) && textureFont != null)
        batch.DrawString(fonts.TextureFonts[textureFont], txt.RenderText, pos, color, entity.GetStyle(x => x.TextureFontSize) ?? 1);
      batch.End();
      graphics.SetRenderTarget(null);

      ta.Texture = ((Texture2D)target).AsContainer();
    }
  }
}
