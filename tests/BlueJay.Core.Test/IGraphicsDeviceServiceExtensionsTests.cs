using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using Microsoft.Xna.Framework;
using Moq;
using System.Linq;
using Xunit;

namespace BlueJay.Core.Test
{
  public class IGraphicsDeviceServiceExtensionsTests
  {
    private static (Mock<IGraphicsDeviceContainer> Graphics, Mock<ITexture2DContainer> Texture) Setup(int width, int height)
    {
      var texture = new Mock<ITexture2DContainer>();
      var graphics = new Mock<IGraphicsDeviceContainer>();
      graphics.Setup(x => x.CreateTexture2D(width, height)).Returns(texture.Object);
      return (graphics, texture);
    }

    [Fact]
    public void CreateRectangleFillsEveryPixelWithTheColor()
    {
      var (graphics, texture) = Setup(4, 3);

      var result = graphics.Object.CreateRectangle(4, 3, Color.Red);

      Assert.Same(texture.Object, result);
      texture.Verify(x => x.SetData(It.Is<Color[]>(d => d.Length == 12 && d.All(c => c == Color.Red))), Times.Once());
    }

    [Fact]
    public void CreateRectangleDefaultsToBlack()
    {
      var (graphics, texture) = Setup(2, 2);

      graphics.Object.CreateRectangle(2, 2);

      texture.Verify(x => x.SetData(It.Is<Color[]>(d => d.Length == 4 && d.All(c => c == Color.Black))), Times.Once());
    }
  }
}
