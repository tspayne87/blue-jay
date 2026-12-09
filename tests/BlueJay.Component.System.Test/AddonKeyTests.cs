using BlueJay.Common.Addons;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlueJay.Component.System.Test
{
  [Collection("KeyHelper Tests")]
  public class AddonKeyTests
  {
    public AddonKeyTests()
    {
      KeyHelper.SetNext(AddonKey.One);
    }

    [Fact]
    public void EqualTests()
    {
      var left = KeyHelper.Create<TextureAddon, BoundsAddon>();
      var right = KeyHelper.Create<BoundsAddon, TextureAddon>();

      Assert.True(left == right);
      Assert.True(3L == right);
      Assert.True(3u == left);
    }

    [Fact]
    public void ObjectEqualTests()
    {
      var left = KeyHelper.Create<TextureAddon, BoundsAddon>();
      object right = KeyHelper.Create<BoundsAddon, TextureAddon>();

      Assert.True(left.Equals(right));
      Assert.False(left.Equals("Unit Test"));
    }

    [Fact]
    public void NotEqualTests()
    {
      var left = KeyHelper.Create<TextureAddon>();
      var right = KeyHelper.Create<BoundsAddon>();

      Assert.True(left != right);
    }

    [Fact]
    public void OverflowEqualTest()
    {
      KeyHelper.SetNext(1UL << 63);
      var left = KeyHelper.Create<TextureAddon, BoundsAddon>();
      var right = KeyHelper.Create<BoundsAddon, TextureAddon>();

      Assert.True(left == right);
      Assert.Equal(left.GetHashCode(), right.GetHashCode());
      Assert.True(left != KeyHelper.Create<TextureAddon>());
    }

    [Fact]
    public void ContainsAllTests()
    {
      var both = KeyHelper.Create<TextureAddon, BoundsAddon>();
      Assert.True(both.ContainsAll(KeyHelper.Create<TextureAddon>()));
      Assert.True(both.ContainsAll(KeyHelper.Create<BoundsAddon, TextureAddon>()));
      Assert.True(both.ContainsAll(AddonKey.None));
      Assert.False(both.ContainsAll(KeyHelper.Create<PositionAddon>()));
      Assert.False(KeyHelper.Create<TextureAddon>().ContainsAll(both));
    }

    [Fact]
    public void OverflowContainsTests()
    {
      // Texture is the last bit of the first word, bounds and position spill into the overflow words
      KeyHelper.SetNext(1UL << 63);
      var texture = KeyHelper.Create<TextureAddon>();
      var bounds = KeyHelper.Create<BoundsAddon>();
      var position = KeyHelper.Create<PositionAddon>();
      var all = texture | bounds | position;

      Assert.Equal((AddonKey)(1UL << 63), texture);
      Assert.True(all.ContainsAll(bounds | texture));
      Assert.True(all.ContainsAll(position));
      Assert.False((texture | bounds).ContainsAll(position));
      Assert.False(texture.ContainsAll(bounds));
      Assert.True((all & bounds) == bounds);
      Assert.True((texture & bounds).IsNone());
      Assert.True(all.ContainsAny(position));
      Assert.False(texture.ContainsAny(bounds | position));
    }

    [Fact]
    public void SetNextResetsGenericCache()
    {
      var first = KeyHelper.Create<VelocityAddon>();
      KeyHelper.SetNext(1UL << 10);
      var second = KeyHelper.Create<VelocityAddon>();

      Assert.Equal((AddonKey)1, first);
      Assert.Equal((AddonKey)(1UL << 10), second);
    }
  }
}
