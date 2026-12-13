using BlueJay.Component.System.Interfaces;
using BlueJay.UI.Rendering;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Addons
{
  /// <summary>
  /// The text addon for rendering text to the screen
  /// </summary>
  public struct TextAddon : IAddon
  {
    /// <summary>
    /// The text that should be rendered on the screen
    /// </summary>
    public string Text { get; set; }

    /// <summary>
    /// The fitted text drawn on the screen, lines separated by new lines. Empty when there is nothing to draw
    /// </summary>
    internal string DrawText { get; set; }

    /// <summary>
    /// Where the text is drawn inside the element, after padding and text alignment, in whole pixels
    /// </summary>
    internal Vector2 DrawOffset { get; set; }

    /// <summary>
    /// The color the text is drawn with, inherited from the element and its ancestors. Hover styles that only change
    /// colors update it without a layout
    /// </summary>
    internal Color DrawColor { get; set; }

    /// <summary>
    /// The font the text is drawn with, only used when <see cref="DrawText"/> is not empty
    /// </summary>
    internal UIFont DrawFont { get; set; }

    /// <summary>
    /// The text the cached fit was made from
    /// </summary>
    internal string? FitSource { get; set; }

    /// <summary>
    /// The width the cached fit was made for
    /// </summary>
    internal int FitWidth { get; set; }

    /// <summary>
    /// The font the cached fit was made with
    /// </summary>
    internal (object? Font, int Size) FitFont { get; set; }

    /// <summary>
    /// The cached fitted text, lines separated by new lines
    /// </summary>
    internal string FitResult { get; set; }

    /// <summary>
    /// The measured size of the cached fitted text
    /// </summary>
    internal Vector2 FitSize { get; set; }

    /// <summary>
    /// Constructor to build out the text addon
    /// </summary>
    /// <param name="text">The default text</param>
    public TextAddon(string text)
    {
      Text = text;
      DrawText = string.Empty;
      DrawOffset = Vector2.Zero;
      DrawColor = Color.Black;
      DrawFont = default;
      FitResult = string.Empty;
    }
  }
}
