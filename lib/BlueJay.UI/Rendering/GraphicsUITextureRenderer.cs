using BlueJay.Core;
using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Rendering
{
  /// <summary>
  /// Draws nine patch backgrounds into render targets on the graphics device
  /// </summary>
  internal class GraphicsUITextureRenderer : IUITextureRenderer
  {
    /// <summary>
    /// The current graphic device we are working with
    /// </summary>
    private readonly IGraphicsDeviceContainer _graphics;

    /// <summary>
    /// The sprite batch used to draw into the render targets
    /// </summary>
    private readonly ISpriteBatchContainer _batch;

    /// <summary>
    /// Constructor to build out the renderer
    /// </summary>
    /// <param name="graphics">The current graphic device we are working with</param>
    /// <param name="batch">The sprite batch used to draw into the render targets</param>
    public GraphicsUITextureRenderer(IGraphicsDeviceContainer graphics, ISpriteBatchContainer batch)
    {
      _graphics = graphics;
      _batch = batch;
    }

    /// <inheritdoc />
    public ITexture2DContainer RenderBackground(NinePatch? ninePatch, Color? color, int width, int height)
    {
      var target = _graphics.CreateRenderTarget2D(width, height);
      _graphics.SetRenderTarget(target);
      _graphics.Clear(Color.Transparent);
      _batch.Begin();
      if (ninePatch != null)
        _batch.DrawNinePatch(ninePatch, width, height, Vector2.Zero, Color.White);
      else if (color != null)
        _batch.DrawRectangle(width, height, Vector2.Zero, color.Value);
      _batch.End();
      _graphics.SetRenderTarget(null);
      return target.AsTexture2DContainer();
    }
  }
}
