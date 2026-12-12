using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.UI.Addons;
using BlueJay.UI.Rendering;
using Microsoft.Xna.Framework;

namespace BlueJay.UI
{
  /// <summary>
  /// Fits text into its element and keeps the text texture in step with it, redrawing only when something visible changed
  /// </summary>
  internal static class UITextRenderer
  {
    /// <summary>
    /// Fits the text into the inner width of the entity (its width minus its padding)
    /// </summary>
    /// <param name="entity">The text entity we are fitting the text for</param>
    /// <param name="text">The text to fit</param>
    /// <param name="width">The full width of the entity</param>
    /// <param name="fonts">The font collection used to measure the text</param>
    /// <param name="size">The measured size of the fitted text</param>
    /// <returns>Will return the fitted text, lines separated by new lines</returns>
    public static string Fit(IEntity entity, string text, int width, IFontCollection fonts, out Vector2 size)
    {
      var padding = entity.GetAddon<StyleAddon>().CurrentStyle.Padding ?? Padding.Zero;
      var fitted = string.IsNullOrEmpty(text) ? string.Empty : entity.FitString(text.Trim(), width - padding.LeftRight, fonts);
      size = fitted.Length == 0 ? Vector2.Zero : entity.MeasureString(fitted, fonts);
      return fitted;
    }

    /// <summary>
    /// Redraws the text texture when the text, color, font, position or size differ from what the current texture shows
    /// </summary>
    /// <param name="renderer">The renderer used to create the texture</param>
    /// <param name="fonts">The font collection used to draw the text</param>
    /// <param name="entity">The text entity being rendered</param>
    /// <param name="fitted">The fitted text to show</param>
    /// <param name="width">The width of the element</param>
    /// <param name="height">The height of the element</param>
    /// <returns>Will return true if the texture was replaced</returns>
    public static bool Update(IUITextureRenderer renderer, IFontCollection fonts, IEntity entity, string fitted, int width, int height)
    {
      var txt = entity.GetAddon<TextAddon>();
      var ta = entity.GetAddon<TextureAddon>();

      var color = entity.GetStyle(x => x.TextColor) ?? Color.Black;
      var hasFont = UIFont.TryResolve(entity, fonts, out var font);
      var drawable = hasFont && fitted.Length > 0 && width > 0 && height > 0;
      var fontKey = hasFont ? ((object?)font.SpriteFont ?? font.TextureFont, font.Size) : (null, 0);
      var size = new Point(width, height);

      // Text is placed inside the padding, and aligned inside the width that is left over
      var position = Vector2.Zero;
      if (drawable)
      {
        var padding = entity.GetAddon<StyleAddon>().CurrentStyle.Padding ?? Padding.Zero;
        var innerWidth = width - padding.LeftRight;
        var measured = font.Measure(fitted);
        position = new Vector2(padding.Left, padding.Top);
        switch (entity.GetStyle(x => x.TextAlign) ?? TextAlign.Center)
        {
          case TextAlign.Center:
            position.X += (innerWidth - measured.X) / 2;
            break;
          case TextAlign.Right:
            position.X += innerWidth - measured.X;
            break;
        }
      }

      if (txt.RenderText == fitted && txt.RenderColor == color && txt.RenderPosition == position
        && txt.RenderSize == size && txt.RenderFont == fontKey && (ta.Texture != null) == drawable)
        return false;

      ta.Texture?.Dispose();
      ta.Texture = drawable ? renderer.RenderText(fitted, font, color, position, width, height) : null;

      txt.RenderText = fitted;
      txt.RenderColor = color;
      txt.RenderPosition = position;
      txt.RenderSize = size;
      txt.RenderFont = fontKey;
      entity.Update(txt);
      entity.Update(ta);
      return true;
    }
  }
}
