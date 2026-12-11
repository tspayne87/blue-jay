using BlueJay.Core;
using BlueJay.Core.Container;
using BlueJay.UI.Rendering;
using Microsoft.Xna.Framework;
using Moq;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Renderer that records what it was asked to draw and hands back mock textures, so layout runs without a graphics device
  /// </summary>
  internal class FakeUITextureRenderer : IUITextureRenderer
  {
    /// <summary>
    /// A text render request
    /// </summary>
    public record TextCall(string Text, Color Color, Vector2 Position, int Width, int Height, Mock<ITexture2DContainer> Texture);

    /// <summary>
    /// A background render request
    /// </summary>
    public record BackgroundCall(NinePatch? NinePatch, Color? Color, int Width, int Height, Mock<ITexture2DContainer> Texture);

    /// <summary>
    /// Every text render request in order
    /// </summary>
    public List<TextCall> TextCalls { get; } = new List<TextCall>();

    /// <summary>
    /// Every background render request in order
    /// </summary>
    public List<BackgroundCall> BackgroundCalls { get; } = new List<BackgroundCall>();

    /// <inheritdoc />
    public ITexture2DContainer RenderText(string text, UIFont font, Color color, Vector2 position, int width, int height)
    {
      var texture = CreateTexture(width, height);
      TextCalls.Add(new TextCall(text, color, position, width, height, texture));
      return texture.Object;
    }

    /// <inheritdoc />
    public ITexture2DContainer RenderBackground(NinePatch? ninePatch, Color? color, int width, int height)
    {
      var texture = CreateTexture(width, height);
      BackgroundCalls.Add(new BackgroundCall(ninePatch, color, width, height, texture));
      return texture.Object;
    }

    /// <summary>
    /// Creates a mock texture of the given size
    /// </summary>
    private static Mock<ITexture2DContainer> CreateTexture(int width, int height)
    {
      var texture = new Mock<ITexture2DContainer>();
      texture.Setup(x => x.Width).Returns(width);
      texture.Setup(x => x.Height).Returns(height);
      return texture;
    }
  }
}
