using BlueJay.Core.Container;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlueJay.Core.Containers
{
  /// <summary>
  /// A container for the graphics device.
  /// </summary>
  public interface IGraphicsDeviceContainer
  {
    /// <summary>
    /// Helper method meant to create a containing texture into the system
    /// </summary>
    /// <param name="width">The current width of the texture being created</param>
    /// <param name="height">The height of the texture being created</param>
    /// <returns>Will return the texture container</returns>
    ITexture2DContainer CreateTexture2D(int width, int height);

    /// <summary>
    /// Helper method meant to create a containing render target into the system
    /// </summary>
    /// <param name="width">The current width of the render target being created</param>
    /// <param name="height">The height of the render target being created</param>
    /// <returns>Will return the render target container</returns>
    IRenderTarget2DContainer CreateRenderTarget2D(int width, int height);

    /// <summary>
    /// Sets the render target for the graphics device.
    /// </summary>
    /// <param name="renderTarget">The current texture for the render target</param>
    void SetRenderTarget(IRenderTarget2DContainer? renderTarget);

    /// <summary>
    /// Wrapper method for <see cref="GraphicsDevice.Clear(Color)"/>
    /// </summary>
    /// <param name="color">The color to clear the screen to</param>
    void Clear(Color color);

    /// <summary>
    /// Wrapper method for <see cref="GraphicsDevice.Clear(ClearOptions, Color, float, int)"/>
    /// </summary>
    /// <param name="options">Which buffers to clear</param>
    /// <param name="color">The color to clear the screen to</param>
    /// <param name="depth">The value to clear the depth buffer to</param>
    /// <param name="stencil">The value to clear the stencil buffer to</param>
    void Clear(ClearOptions options, Color color, float depth, int stencil);

    /// <summary>
    /// Wrapper method for <see cref="GraphicsDevice.Clear(ClearOptions, Vector4, float, int)"/>
    /// </summary>
    /// <param name="options">Which buffers to clear</param>
    /// <param name="color">The color to clear the screen to</param>
    /// <param name="depth">The value to clear the depth buffer to</param>
    /// <param name="stencil">The value to clear the stencil buffer to</param>
    void Clear(ClearOptions options, Vector4 color, float depth, int stencil);
  }
}
