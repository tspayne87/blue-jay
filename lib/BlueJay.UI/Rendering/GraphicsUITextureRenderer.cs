using BlueJay.Core;
using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BlueJay.UI.Rendering
{
  /// <summary>
  /// Texture renderer that draws into render targets on the graphics device
  /// </summary>
  internal class GraphicsUITextureRenderer : IUITextureRenderer
  {
    /// <summary>
    /// The current graphic device we are working with
    /// </summary>
    private readonly GraphicsDevice _graphics;

    /// <summary>
    /// The sprite batch used to draw into the render targets
    /// </summary>
    private readonly ISpriteBatchContainer _batch;

    /// <summary>
    /// Constructor to build out the renderer
    /// </summary>
    /// <param name="graphics">The current graphic device we are working with</param>
    /// <param name="batch">The sprite batch used to draw into the render targets</param>
    public GraphicsUITextureRenderer(GraphicsDevice graphics, ISpriteBatchContainer batch)
    {
      _graphics = graphics;
      _batch = batch;
    }

    /// <inheritdoc />
    public ITexture2DContainer RenderText(string text, UIFont font, Color color, Vector2 position, int width, int height)
    {
      var target = new RenderTarget2D(_graphics, width, height);
      _graphics.SetRenderTarget(target);
      _graphics.Clear(Color.Transparent);
      _batch.Begin(samplerState: SamplerState.PointClamp);
      if (font.SpriteFont != null)
        _batch.DrawString(font.SpriteFont, text, position, color);
      else if (font.TextureFont != null)
        _batch.DrawString(font.TextureFont, text, position, color, font.Size);
      _batch.End();
      _graphics.SetRenderTarget(null);
      return ((Texture2D)target).AsContainer();
    }

    /// <inheritdoc />
    public ITexture2DContainer RenderBackground(NinePatch? ninePatch, Color? color, int width, int height)
    {
      var target = new RenderTarget2D(_graphics, width, height);
      _graphics.SetRenderTarget(target);
      _graphics.Clear(Color.Transparent);
      _batch.Begin();
      if (ninePatch != null)
        _batch.DrawNinePatch(ninePatch, width, height, Vector2.Zero, Color.White);
      else if (color != null)
        _batch.DrawRectangle(width, height, Vector2.Zero, color.Value);
      _batch.End();
      _graphics.SetRenderTarget(null);
      return ((Texture2D)target).AsContainer();
    }
  }
}
