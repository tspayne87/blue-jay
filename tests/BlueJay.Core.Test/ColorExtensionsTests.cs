using Microsoft.Xna.Framework;
using System;
using Xunit;

namespace BlueJay.Core.Test
{
  public class ColorExtensionsTests
  {
    [Theory]
    [InlineData("#FF8000", 255, 128, 0, 255)]
    [InlineData("ff800040", 255, 128, 0, 64)]
    [InlineData("#00000000", 0, 0, 0, 0)]
    public void HexIsReadAsRgba(string hex, int r, int g, int b, int a)
    {
      Assert.Equal(new Color(r, g, b, a), hex.FromRGBAHex());
    }

    [Theory]
    [InlineData("")]
    [InlineData("#FFF")]
    [InlineData("#FFFFFFF")]
    public void BadLengthsAreRejected(string hex)
    {
      Assert.Throws<ArgumentException>(() => hex.FromRGBAHex());
    }
  }
}
