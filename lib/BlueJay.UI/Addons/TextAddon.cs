using BlueJay.Component.System.Interfaces;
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
    /// The text that will be used to render to the screen
    /// </summary>
    public string RenderText { get; set; }

    /// <summary>
    /// The text color the current texture was rendered with, used to know when a hover change needs a redraw
    /// </summary>
    public Color? RenderColor { get; set; }

    /// <summary>
    /// Where the text was drawn inside the current texture
    /// </summary>
    internal Vector2 RenderPosition { get; set; }

    /// <summary>
    /// The size of the current texture
    /// </summary>
    internal Point RenderSize { get; set; }

    /// <summary>
    /// The font (sprite or texture font) and size the current texture was drawn with
    /// </summary>
    internal (object? Font, int Size) RenderFont { get; set; }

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
      RenderText = string.Empty;
      RenderColor = null;
      FitResult = string.Empty;
    }
  }
}
