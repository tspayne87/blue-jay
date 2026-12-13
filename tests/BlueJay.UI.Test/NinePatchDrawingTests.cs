using BlueJay.Common.Events.Mouse;
using BlueJay.Core;
using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using BlueJay.Events;
using BlueJay.UI.Events.EventListeners;
using BlueJay.UI.Factories;
using BlueJay.UI.Layout;
using BlueJay.UI.Systems;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Moq;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Tests for drawing nine patches straight from their texture each frame, instead of caching them in a texture per element
  /// </summary>
  public class NinePatchDrawingTests : UITestBase
  {
    [Fact]
    public void ANinePatchIsDrawnStretchedAtTheElementsPlaceAndSize()
    {
      var patch = NinePatch();
      var root = Provider.AddContainer(new Style() { Padding = new Padding(10) });
      var panel = Provider.AddContainer(new Style() { NinePatch = patch, Height = 40, BackgroundColor = Color.Blue }, parent: root);
      Layout();

      var batch = Draw();

      batch.Verify(x => x.DrawStretchedNinePatch(patch, 80, 40, new Vector2(10, 10), Color.White), Times.Once());

      // The nine patch replaces the background color, like it did when it was cached
      batch.Verify(x => x.DrawRectangle(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<Vector2>(), It.IsAny<Color>()), Times.Never());
      batch.Verify(x => x.Draw(It.IsAny<ITexture2DContainer>(), It.IsAny<Vector2>(), It.IsAny<Color>()), Times.Never());
    }

    [Fact]
    public void AnElementWithNoSizeDrawsNoNinePatch()
    {
      Provider.AddContainer(new Style() { NinePatch = NinePatch(), Width = 0, Height = 0 });
      Layout();

      var batch = Draw();

      batch.Verify(x => x.DrawStretchedNinePatch(It.IsAny<NinePatch>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<Vector2>(), It.IsAny<Color>()), Times.Never());
    }

    [Fact]
    public void AHoverThatSwapsTheNinePatchNeedsNoLayout()
    {
      Provider.AddEventListener<UIMouseMoveEventListener, MouseMoveEvent>();
      var normal = NinePatch();
      var hover = NinePatch();
      Provider.AddContainer(new Style() { NinePatch = normal, Height = 30 }, new ChildStyle() { NinePatch = hover });
      Layout();

      var layout = Provider.GetRequiredService<UILayoutService>();
      Events.DispatchEventNow(new MouseMoveEvent() { Position = new Point(5, 5) });
      Assert.False(layout.IsLayoutRequested);

      var batch = Draw();
      batch.Verify(x => x.DrawStretchedNinePatch(hover, 100, 30, Vector2.Zero, Color.White), Times.Once());
      batch.Verify(x => x.DrawStretchedNinePatch(normal, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<Vector2>(), It.IsAny<Color>()), Times.Never());
    }

    [Fact]
    public void AResizedElementDrawsItsNinePatchAtTheNewSize()
    {
      var patch = NinePatch();
      Provider.AddContainer(new Style() { NinePatch = patch, Height = 30 });
      Layout(100);
      Layout(60);

      Draw().Verify(x => x.DrawStretchedNinePatch(patch, 60, 30, Vector2.Zero, Color.White), Times.Once());
    }

    /// <summary>
    /// Draws the UI into a mock sprite batch
    /// </summary>
    private Mock<ISpriteBatchContainer> Draw()
    {
      var batch = new Mock<ISpriteBatchContainer>();
      new UIRenderingSystem(batch.Object, Provider.GetRequiredService<UILayoutService>()).OnDraw();
      return batch;
    }

    /// <summary>
    /// A 27 x 27 nine patch with a mock texture
    /// </summary>
    private static NinePatch NinePatch()
    {
      var texture = new Mock<ITexture2DContainer>();
      texture.Setup(x => x.Width).Returns(27);
      texture.Setup(x => x.Height).Returns(27);
      return new NinePatch(texture.Object);
    }
  }
}
