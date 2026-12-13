using BlueJay.Component.System.Interfaces;
using BlueJay.UI.Addons;
using BlueJay.UI.Rendering;
using Microsoft.Xna.Framework;

namespace BlueJay.UI
{
  /// <summary>
  /// Fits text into its element and works out how it is drawn: what text, where inside the element, the color and the
  /// font. The text is drawn straight to the screen by <see cref="Systems.UIRenderingSystem"/>, nothing is cached on the
  /// graphics device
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
    /// Sets what the rendering system draws for a text entity: the fitted text, its offset inside the element, its color
    /// and its font. Nothing is drawn when there is no font, no text or no room
    /// </summary>
    /// <param name="entity">The text entity being placed</param>
    /// <param name="fitted">The fitted text to show</param>
    /// <param name="measured">The measured size of the fitted text</param>
    /// <param name="hasFont">If the entity has a font</param>
    /// <param name="font">The font of the entity</param>
    /// <param name="padding">The padding of the entity</param>
    /// <param name="color">The text color the entity inherits</param>
    /// <param name="align">The text alignment the entity inherits</param>
    /// <param name="width">The width of the element</param>
    /// <param name="height">The height of the element</param>
    public static void Place(IEntity entity, string fitted, Vector2 measured, bool hasFont, in UIFont font,
      Padding padding, Color color, TextAlign align, int width, int height)
    {
      var txt = entity.GetAddon<TextAddon>();
      var drawable = hasFont && fitted.Length > 0 && width > 0 && height > 0;

      // Text is placed inside the padding, and aligned inside the width that is left over. Whole pixels keep it sharp
      var offset = Vector2.Zero;
      if (drawable)
      {
        var innerWidth = width - padding.LeftRight;
        offset = new Vector2(padding.Left, padding.Top);
        switch (align)
        {
          case TextAlign.Center:
            offset.X += (innerWidth - measured.X) / 2;
            break;
          case TextAlign.Right:
            offset.X += innerWidth - measured.X;
            break;
        }
        offset = new Vector2(MathF.Round(offset.X), MathF.Round(offset.Y));
      }

      txt.DrawText = drawable ? fitted : string.Empty;
      txt.DrawOffset = offset;
      txt.DrawColor = color;
      txt.DrawFont = drawable ? font : default;
      entity.Update(txt);
    }

    /// <summary>
    /// The identity of a font: the font object and the size it is drawn at
    /// </summary>
    private static (object? Font, int Size) FontKey(bool hasFont, in UIFont font)
      => hasFont ? ((object?)font.SpriteFont ?? font.TextureFont, font.Size) : (null, 0);
  }
}
