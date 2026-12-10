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
    public void AdvanceCarriesFractionalMillisecondsSoTimersDoNotDrift()
    {
      var service = new DeltaService();
      var frame = TimeSpan.FromTicks(166667); // 60 fps, 16.6667ms
      var total = 0;

      for (var i = 0; i < 60; ++i)
      {
        service.Advance(frame);
        Assert.InRange(service.Delta, 16, 17);
        total += service.Delta;
      }

      // 60 frames of 16.6667ms is 1000ms, truncating each frame would only give 960ms
      Assert.Equal(1000, total);
    }
  }
}
