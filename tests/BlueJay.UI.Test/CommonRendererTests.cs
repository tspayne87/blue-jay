using BlueJay.Common.Addons;
using BlueJay.Common.Systems;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using BlueJay.UI.Factories;
using BlueJay.UI.Layout;
using BlueJay.UI.Systems;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Moq;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Tests for views that run the common RenderingSystem next to the UI: UI images and sprites are drawn once, by the UI
  /// </summary>
  public class CommonRendererTests : UITestBase
  {
    [Fact]
    public void TheCommonRendererLeavesUIImagesToTheUI()
    {
      var image = new Mock<ITexture2DContainer>();
      image.Setup(x => x.Width).Returns(16);
      image.Setup(x => x.Height).Returns(16);
      Game.Content.Add("Icon", image.Object);
      Provider.AddUITexture(new UITextureOptions("Icon"));

      var sprite = new Mock<ITexture2DContainer>().Object;
      var entities = Provider.GetRequiredService<IEntityCollection>();
      var player = entities.Add(entities.Create(), "Game");
      player.Add(new PositionAddon(new Vector2(40, 40)));
      player.Add(new TextureAddon(sprite));
      Layout();

      // Created the way AddSystem creates it, so the UI's registration reaches it through DI
      var batch = new Mock<ISpriteBatchContainer>();
      ActivatorUtilities.CreateInstance<RenderingSystem>(Provider, batch.Object).OnDraw();
      new UIRenderingSystem(batch.Object, Provider.GetRequiredService<UILayoutService>()).OnDraw();

      // Any draw call at all that uses the UI image: only the UI renderer's one
      Assert.Single(batch.Invocations, x => x.Arguments.Contains(image.Object));
      batch.Verify(x => x.Draw(sprite, new Vector2(40, 40), null, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f), Times.Once());
    }

    [Fact]
    public void CallingAddUITwiceNamesTheUILayerOnce()
    {
      var services = new ServiceCollection().AddUI().AddUI();

      Assert.Single(services, x => x.ImplementationInstance is SeparatelyDrawnLayer layer && layer.Name == UIStatic.LayerName);
    }
  }
}
