using BlueJay.Common.Addons;
using BlueJay.Common.Systems;
using Microsoft.Xna.Framework;

namespace BlueJay.Common.Test
{
  public class VelocitySystemTests : SystemTestBase
  {
    public VelocitySystemTests() => Provider.AddSystem<VelocitySystem>();

    [Fact]
    public void VelocityIsInUnitsPerSecond()
    {
      var entity = AddEntity(e => e.Add(new PositionAddon(Vector2.Zero)), e => e.Add(new VelocityAddon(new Vector2(60, -30))));

      Game.NextTick(TimeSpan.FromSeconds(0.5));

      var position = entity.GetAddon<PositionAddon>().Position;
      Assert.Equal(30, position.X, 3);
      Assert.Equal(-15, position.Y, 3);
    }

    [Fact]
    public void DistanceDoesNotDependOnFrameRate()
    {
      var slow = AddEntity(e => e.Add(new PositionAddon(Vector2.Zero)), e => e.Add(new VelocityAddon(new Vector2(100, 0))));

      // 30 frames at 30fps
      for (var i = 0; i < 30; ++i)
        Game.NextTick(TimeSpan.FromSeconds(1.0 / 30));
      var thirtyFps = slow.GetAddon<PositionAddon>().Position.X;

      slow.Update(new PositionAddon(Vector2.Zero));

      // 120 frames at 120fps
      for (var i = 0; i < 120; ++i)
        Game.NextTick(TimeSpan.FromSeconds(1.0 / 120));
      var oneTwentyFps = slow.GetAddon<PositionAddon>().Position.X;

      Assert.Equal(100, thirtyFps, 2);
      Assert.Equal(100, oneTwentyFps, 2);
    }
  }
}
