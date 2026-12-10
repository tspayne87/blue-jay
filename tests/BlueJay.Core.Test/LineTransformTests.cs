using System;
using BlueJay.Core.Containers;
using Microsoft.Xna.Framework;
using Xunit;

namespace BlueJay.Core.Test
{
  public class LineTransformTests
  {
    [Fact]
    public void HorizontalLineIsNotRotatedAndStretchesAlongX()
    {
      var (angle, scale) = SpriteBatchContainer.LineTransform(new Vector2(10, 10), new Vector2(40, 10), 3);
      Assert.Equal(0f, angle, 4);
      Assert.Equal(new Vector2(30, 3), scale);
    }

    [Fact]
    public void LinePointsFromTheFirstPointToTheSecond()
    {
      var (down, _) = SpriteBatchContainer.LineTransform(Vector2.Zero, new Vector2(0, 20), 1);
      Assert.Equal(MathF.PI / 2, down, 4);

      var (left, scale) = SpriteBatchContainer.LineTransform(new Vector2(20, 0), Vector2.Zero, 2);
      Assert.Equal(MathF.PI, left, 4);
      Assert.Equal(new Vector2(20, 2), scale);
    }
  }
}
