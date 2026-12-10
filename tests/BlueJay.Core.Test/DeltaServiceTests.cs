using System;
using Xunit;

namespace BlueJay.Core.Test
{
  public class DeltaServiceTests
  {
    [Fact]
    public void Create()
    {
      var service = new DeltaService() { Delta = 1000, DeltaSeconds = 1 };

      Assert.Equal(1000, service.Delta);
      Assert.Equal(1, service.DeltaSeconds);
    }

    [Fact]
    public void AdvanceUsesTheWholeElapsedTimeForLongFrames()
    {
      var service = new DeltaService();

      service.Advance(TimeSpan.FromMilliseconds(1500));

      Assert.Equal(1500, service.Delta);
      Assert.Equal(1.5, service.DeltaSeconds);
    }

    [Fact]
    public void AdvanceKeepsFractionalMillisecondsSoTimersDoNotDrift()
    {
      var service = new DeltaService();
      var frame = TimeSpan.FromTicks(166667); // 60 fps, 16.6667ms
      var total = 0f;

      for (var i = 0; i < 60; ++i)
      {
        service.Advance(frame);
        Assert.Equal(16.6667f, service.Delta, 3);
        total += service.Delta;
      }

      // 60 frames of 16.6667ms is 1000ms, truncating each frame to whole milliseconds would only give 960ms
      Assert.Equal(1000f, total, 1);
    }
  }
}
