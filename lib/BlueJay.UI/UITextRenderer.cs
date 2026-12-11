using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.UI.Addons;
using BlueJay.UI.Rendering;
using Microsoft.Xna.Framework;

namespace BlueJay.UI
{
  /// <summary>
  /// Shared helper that turns the text on a text entity into a texture, used both by layout and by hover style changes
  /// </summary>
  internal static class UITextRenderer
  {
    /// <summary>
    /// Fits the text into the inner width of the entity (its width minus its padding) and stores the result on the text addon
    /// </summary>
    /// <param name="entity">The text entity we are fitting the text for</param>
    /// <param name="txt">The text addon of the entity, its render text will be updated</param>
    /// <param name="width">The full width of the entity</param>
    /// <param name="fonts">The font collection used to measure the text</param>
    /// <returns>Will return the measured size of the fitted text</returns>
    public static Vector2 Fit(IEntity entity, ref TextAddon txt, int width, IFontCollection fonts)
    {
      var padding = entity.GetAddon<StyleAddon>().CurrentStyle.Padding ?? Padding.Zero;
      txt.RenderText = string.IsNullOrEmpty(txt.Text) ? string.Empty : entity.FitString(txt.Text.Trim(), width - padding.LeftRight, fonts);
      return txt.RenderText.Length == 0 ? Vector2.Zero : entity.MeasureString(txt.RenderText, fonts);
    }

    /// <summary>
    /// Renders the already fitted text into a new texture, disposing the previous texture
    /// </summary>
    /// <param name="renderer">The renderer used to create the texture</param>
    /// <param name="fonts">The font collection used to draw the text</param>
    /// <param name="entity">The text entity being rendered</param>
    /// <param name="txt">The text addon of the entity, its render color will be updated</param>
    /// <param name="ta">The texture addon of the entity, its texture will be replaced</param>
    /// <param name="width">The width of the texture</param>
    /// <param name="height">The height of the texture</param>
    public static void Render(IUITextureRenderer renderer, IFontCollection fonts, IEntity entity, ref TextAddon txt, ref TextureAddon ta, int width, int height)
    {
      ta.Texture?.Dispose();
      ta.Texture = null;

      var color = entity.GetStyle(x => x.TextColor) ?? Color.Black;
      txt.RenderColor = color;

      if (string.IsNullOrEmpty(txt.RenderText) || width <= 0 || height <= 0 || !UIFont.TryResolve(entity, fonts, out var font))
        return;

      // Text is placed inside the padding, and aligned inside the width that is left over
      var padding = entity.GetAddon<StyleAddon>().CurrentStyle.Padding ?? Padding.Zero;
      var innerWidth = width - padding.LeftRight;
      var size = font.Measure(txt.RenderText);
      var pos = new Vector2(padding.Left, padding.Top);
      switch (entity.GetStyle(x => x.TextAlign) ?? TextAlign.Center)
      {
        case TextAlign.Center:
          pos.X += (innerWidth - size.X) / 2;
          break;
        case TextAlign.Right:
          pos.X += innerWidth - size.X;
          break;
      }

      ta.Texture = renderer.RenderText(txt.RenderText, font, color, pos, width, height);
    }
  }
}
