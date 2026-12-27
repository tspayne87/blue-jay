using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Creates textures that only remember what happened to them
/// </summary>
internal sealed class FakeGraphicsDevice : IGraphicsDeviceContainer
{
  public readonly List<FakeTexture> Textures = new();

  public ITexture2DContainer CreateTexture2D(int width, int height)
  {
    Textures.Add(new FakeTexture(width, height));
    return Textures[^1];
  }

  public IRenderTarget2DContainer CreateRenderTarget2D(int width, int height) => throw new NotSupportedException();
  public void SetRenderTarget(IRenderTarget2DContainer? renderTarget) => throw new NotSupportedException();
  public void Clear(Color color) => throw new NotSupportedException();
  public void Clear(ClearOptions options, Color color, float depth, int stencil) => throw new NotSupportedException();
  public void Clear(ClearOptions options, Vector4 color, float depth, int stencil) => throw new NotSupportedException();
}

internal sealed class FakeTexture(int width, int height) : ITexture2DContainer
{
  public readonly int CreatedOn = Environment.CurrentManagedThreadId;
  public Color[] Pixels = [];
  public int Disposes;
  public Texture2D? Current { get; set; }
  public int Width => width;
  public int Height => height;
  public void SetData<T>(T[] data) where T : struct => Pixels = (Color[])(object)data;
  public void Dispose() => ++Disposes;
}
