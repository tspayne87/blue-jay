using BlueJay.Common.Addons;
using BlueJay.Common.Systems;

namespace BlueJay.Common.Test
{
  public class FrameUpdateSystemTests : SystemTestBase
  {
    public FrameUpdateSystemTests() => Provider.AddSystem<FrameUpdateSystem>();

    [Fact]
    public void AdvancesOneFramePerTickAmount()
    {
      var entity = AddEntity(e => e.Add(new FrameAddon(frameCount: 4, frameTickAmount: 100)));

      Game.NextTick(TimeSpan.FromMilliseconds(60));
      Assert.Equal(0, entity.GetAddon<FrameAddon>().Frame);

      Game.NextTick(TimeSpan.FromMilliseconds(60));
      Assert.Equal(1, entity.GetAddon<FrameAddon>().Frame);
      Assert.Equal(80, entity.GetAddon<FrameAddon>().FrameTick);
    }

    [Fact]
    public void CatchesUpSeveralFramesAfterASlowFrame()
    {
      var entity = AddEntity(e => e.Add(new FrameAddon(frameCount: 10, frameTickAmount: 100)));

      Game.NextTick(TimeSpan.FromMilliseconds(350));

      var fa = entity.GetAddon<FrameAddon>();
      Assert.Equal(3, fa.Frame);
      Assert.Equal(50, fa.FrameTick);
    }

    [Fact]
    public void WrapsBackToTheStartingFrame()
    {
      var entity = AddEntity(e => e.Add(new FrameAddon(frameCount: 3, frameTickAmount: 100, frame: 2)));

      // Frames run 2,3,4 then wrap, three frames from frame 2 are 3,4,2
      Game.NextTick(TimeSpan.FromMilliseconds(300));

      Assert.Equal(2, entity.GetAddon<FrameAddon>().Frame);
    }

    [Fact]
    public void ZeroTickAmountNeverAdvances()
    {
      var entity = AddEntity(e => e.Add(new FrameAddon(frameCount: 3, frameTickAmount: 0)));

      Game.NextTick(TimeSpan.FromSeconds(5));

      Assert.Equal(0, entity.GetAddon<FrameAddon>().Frame);
    }
  }
}
