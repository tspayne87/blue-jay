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
    public void StretchedCornersKeepTheirSizeAndTheRestStretches()
    {
      var patch = new NinePatch(Texture(30, 30));

      var (sources, destinations) = Pieces(patch, 100, 50, new Point(5, 7));

      Assert.Equal(new[]
      {
        new Rectangle(0, 0, 10, 10), new Rectangle(10, 0, 10, 10), new Rectangle(20, 0, 10, 10),
        new Rectangle(0, 10, 10, 10), new Rectangle(10, 10, 10, 10), new Rectangle(20, 10, 10, 10),
        new Rectangle(0, 20, 10, 10), new Rectangle(10, 20, 10, 10), new Rectangle(20, 20, 10, 10),
      }, sources);
      Assert.Equal(new[]
      {
        new Rectangle(5, 7, 10, 10), new Rectangle(15, 7, 80, 10), new Rectangle(95, 7, 10, 10),
        new Rectangle(5, 17, 10, 30), new Rectangle(15, 17, 80, 30), new Rectangle(95, 17, 10, 30),
        new Rectangle(5, 47, 10, 10), new Rectangle(15, 47, 80, 10), new Rectangle(95, 47, 10, 10),
      }, destinations);
    }

    [Fact]
    public void AnAreaOfExactlyTwoCornersHasNoMiddle()
    {
      var patch = new NinePatch(Texture(30, 30));

      var (sources, destinations) = Pieces(patch, 20, 20, Point.Zero);

      Assert.Equal(new[] { patch.TopLeft, patch.TopRight, patch.BottomLeft, patch.BottomRight }, sources);
      Assert.Equal(new[]
      {
        new Rectangle(0, 0, 10, 10), new Rectangle(10, 0, 10, 10),
        new Rectangle(0, 10, 10, 10), new Rectangle(10, 10, 10, 10),
      }, destinations);
    }

    [Fact]
    public void CornersShrinkToFitASmallAreaAndShowTheirOuterPart()
    {
      var patch = new NinePatch(Texture(30, 30));

      var (sources, destinations) = Pieces(patch, 7, 30, Point.Zero);

      // 7 wide: the left corners take 3 and show their left part, the right ones take 4 and show their right part
      Assert.Equal(new Rectangle(0, 0, 3, 10), sources[0]);
      Assert.Equal(new Rectangle(26, 0, 4, 10), sources[1]);
      Assert.Equal(new Rectangle(0, 0, 3, 10), destinations[0]);
      Assert.Equal(new Rectangle(3, 0, 4, 10), destinations[1]);
      Assert.Equal(6, sources.Length);
    }

    [Fact]
    public void AnEmptyAreaHasNoPieces()
    {
      var patch = new NinePatch(Texture(30, 30));

      Assert.Empty(Pieces(patch, 0, 40, Point.Zero).Sources);
      Assert.Empty(Pieces(patch, -5, -5, Point.Zero).Sources);
    }

    private static (Rectangle[] Sources, Rectangle[] Destinations) Pieces(NinePatch patch, int width, int height, Point position)
    {
      var sources = new Rectangle[9];
      var destinations = new Rectangle[9];
      var count = patch.GetStretchedPieces(width, height, position, sources, destinations);
      return (sources[..count], destinations[..count]);
    }

    [Fact]
    public void SizesThatDoNotDivideByThreeAreRejected()
    {
      Assert.Throws<ArgumentException>(() => new NinePatch(Texture(31, 30)));
      Assert.Throws<ArgumentException>(() => new NinePatch(Texture(30, 31)));
    }
  }
}
