using BlueJay.Core;
using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Rendering
{
  /// <summary>
  /// Creates the textures the UI caches for its elements, kept behind an interface so layout can run without a graphics device
  /// </summary>
  internal interface IUITextureRenderer
  {
    /// <summary>
    /// Renders already fitted text into a new texture
    /// </summary>
    /// <param name="text">The fitted text, lines separated by new lines</param>
    /// <param name="font">The font to draw the text with</param>
    /// <param name="color">The color of the text</param>
    /// <param name="position">Where the text should be drawn inside the texture</param>
    /// <param name="width">The width of the texture</param>
    /// <param name="height">The height of the texture</param>
    /// <returns>Will return the generated texture</returns>
    ITexture2DContainer RenderText(string text, UIFont font, Color color, Vector2 position, int width, int height);

    /// <summary>
    /// Renders the background of an element, using the nine patch when one is given and the color otherwise
    /// </summary>
    /// <param name="ninePatch">The nine patch to draw, if any</param>
    /// <param name="color">The background color to draw when no nine patch is given</param>
    /// <param name="width">The width of the texture</param>
    /// <param name="height">The height of the texture</param>
    /// <returns>Will return the generated texture</returns>
    ITexture2DContainer RenderBackground(NinePatch? ninePatch, Color? color, int width, int height);
  }
}
