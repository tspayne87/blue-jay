using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.UI.Addons;
using BlueJay.UI.Rendering;
using Microsoft.Xna.Framework;

namespace BlueJay.UI
{
  /// <summary>
  /// Fits text into its element and keeps the text texture in step with it, redoing either only when something it
  /// depends on changed
  /// </summary>
  internal static class UITextRenderer
  {
    /// <summary>
    /// Fits the text into the inner width of the entity (its width minus its padding), reusing the last fit when the
    /// text, the width and the font are the same as last time
    /// </summary>
    /// <param name="entity">The text entity we are fitting the text for</param>
    /// <param name="width">The full width of the entity</param>
    /// <param name="padding">The padding of the entity</param>
    /// <param name="hasFont">If the entity has a font, text without one is not wrapped or measured</param>
    /// <param name="font">The font of the entity</param>
    /// <param name="size">The measured size of the fitted text</param>
    /// <returns>Will return the fitted text, lines separated by new lines</returns>
    public static string Fit(IEntity entity, int width, Padding padding, bool hasFont, in UIFont font, out Vector2 size)
    {
      var txt = entity.GetAddon<TextAddon>();
      var innerWidth = width - padding.LeftRight;
      var fontKey = FontKey(hasFont, font);

      if (txt.FitSource != null && txt.FitSource == txt.Text && txt.FitWidth == innerWidth && txt.FitFont == fontKey)
      {
        size = txt.FitSize;
        return txt.FitResult;
      }

      var text = txt.Text?.Trim() ?? string.Empty;
      string fitted;
      if (text.Length == 0)
      {
        fitted = string.Empty;
        size = Vector2.Zero;
      }
      else if (hasFont)
      {
        var measure = font;
        fitted = TextWrapper.Wrap(text, innerWidth, x => measure.Measure(x).X);
        size = fitted.Length == 0 ? Vector2.Zero : font.Measure(fitted);
      }
      else
      {
        fitted = text;
        size = Vector2.Zero;
      }

      txt.FitSource = txt.Text ?? string.Empty;
      txt.FitWidth = innerWidth;
      txt.FitFont = fontKey;
      txt.FitResult = fitted;
      txt.FitSize = size;
      entity.Update(txt);
      return fitted;
    }

    /// <summary>
    /// Redraws the text texture when the text, color, font, position or size differ from what the current texture shows
    /// </summary>
    /// <param name="renderer">The renderer used to create the texture</param>
    /// <param name="entity">The text entity being rendered</param>
    /// <param name="fitted">The fitted text to show</param>
    /// <param name="measured">The measured size of the fitted text</param>
    /// <param name="hasFont">If the entity has a font</param>
    /// <param name="font">The font of the entity</param>
    /// <param name="padding">The padding of the entity</param>
    /// <param name="color">The text color the entity inherits</param>
    /// <param name="align">The text alignment the entity inherits</param>
    /// <param name="width">The width of the element</param>
    /// <param name="height">The height of the element</param>
    /// <returns>Will return true if the texture was replaced</returns>
    public static bool Update(IUITextureRenderer renderer, IEntity entity, string fitted, Vector2 measured, bool hasFont, in UIFont font,
      Padding padding, Color color, TextAlign align, int width, int height)
    {
      var txt = entity.GetAddon<TextAddon>();
      var ta = entity.GetAddon<TextureAddon>();

      var drawable = hasFont && fitted.Length > 0 && width > 0 && height > 0;
      var fontKey = FontKey(hasFont, font);
      var size = new Point(width, height);

      // Text is placed inside the padding, and aligned inside the width that is left over
      var position = Vector2.Zero;
      if (drawable)
      {
        var innerWidth = width - padding.LeftRight;
        position = new Vector2(padding.Left, padding.Top);
        switch (align)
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

    /// <summary>
    /// The identity of a font: the font object and the size it is drawn at
    /// </summary>
    private static (object? Font, int Size) FontKey(bool hasFont, in UIFont font)
      => hasFont ? ((object?)font.SpriteFont ?? font.TextureFont, font.Size) : (null, 0);
  }
}
