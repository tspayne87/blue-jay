using BlueJay.Common.Systems;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Containers;
using BlueJay.Core;
using BlueJay.Core.Interfaces;
using BlueJay.Events.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Moq;

namespace BlueJay.Common.Test
{
  public class FPSSystemTests : SystemTestBase
  {
    private readonly ISpriteFontContainer _font = new Mock<ISpriteFontContainer>().Object;

    public FPSSystemTests()
    {
      Provider.GetRequiredService<IFontCollection>().SpriteFonts["fps"] = _font;
      Provider.AddSystem<FPSSystem>("fps");
    }

    [Fact]
    public void CountsDrawnFramesNotUpdates()
    {
      var processor = Provider.GetRequiredService<IEventProcessor>();
      var delta = (DeltaService)Provider.GetRequiredService<IDeltaService>();

      // A fixed time step running two 10ms updates for every draw, 100 updates and 50 draws in one second
      for (var i = 0; i < 50; ++i)
      {
        delta.Advance(TimeSpan.FromMilliseconds(10));
        processor.Update();
        delta.Advance(TimeSpan.FromMilliseconds(10));
        processor.Update();
        processor.Draw();
      }

      Game.SpriteBatch.Verify(x => x.DrawString(_font, "fps: 50", It.IsAny<Vector2>(), It.IsAny<Color>()), Times.Once());
      Game.SpriteBatch.Verify(x => x.DrawString(_font, "fps: 100", It.IsAny<Vector2>(), It.IsAny<Color>()), Times.Never());
    }
  }
}
