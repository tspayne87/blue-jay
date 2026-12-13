using BlueJay.Core;
using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Rendering
{
  /// <summary>
  /// Creates the nine patch backgrounds the UI caches for its elements, kept behind an interface so layout can run without a
  /// graphics device. Nine patches are tiled, so a large one is thousands of quads: drawing it once into a texture is cheaper
  /// than drawing it every frame. Text is drawn directly and needs no texture
  /// </summary>
  internal interface IUITextureRenderer
  {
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
