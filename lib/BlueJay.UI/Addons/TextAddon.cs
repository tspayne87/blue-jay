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
    /// Constructor to build out the text addon
    /// </summary>
    /// <param name="text">The default text</param>
    public TextAddon(string text)
    {
      Text = text;
      RenderText = string.Empty;
      RenderColor = null;
    }
  }
}
