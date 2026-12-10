using BlueJay.Core.Container;
using Microsoft.Xna.Framework;
using Moq;
using System;
using Xunit;

namespace BlueJay.Core.Test
{
  public class NinePatchTests
  {
    private static ITexture2DContainer Texture(int width, int height)
    {
      var texture = new Mock<ITexture2DContainer>();
      texture.Setup(x => x.Width).Returns(width);
      texture.Setup(x => x.Height).Returns(height);
      return texture.Object;
    }

    [Fact]
    public void TextureIsSplitIntoNineEqualPieces()
    {
      var patch = new NinePatch(Texture(30, 60));

      Assert.Equal(new Point(10, 20), patch.Break);
      Assert.Equal(new Rectangle(0, 0, 10, 20), patch.TopLeft);
      Assert.Equal(new Rectangle(10, 0, 10, 20), patch.Top);
      Assert.Equal(new Rectangle(20, 0, 10, 20), patch.TopRight);
      Assert.Equal(new Rectangle(0, 20, 10, 20), patch.MiddleLeft);
      Assert.Equal(new Rectangle(10, 20, 10, 20), patch.Middle);
      Assert.Equal(new Rectangle(20, 20, 10, 20), patch.MiddleRight);
      Assert.Equal(new Rectangle(0, 40, 10, 20), patch.BottomLeft);
      Assert.Equal(new Rectangle(10, 40, 10, 20), patch.Bottom);
      Assert.Equal(new Rectangle(20, 40, 10, 20), patch.BottomRight);
    }

    [Fact]
    public void SizesThatDoNotDivideByThreeAreRejected()
    {
      Assert.Throws<ArgumentException>(() => new NinePatch(Texture(31, 30)));
      Assert.Throws<ArgumentException>(() => new NinePatch(Texture(30, 31)));
    }
  }
}
