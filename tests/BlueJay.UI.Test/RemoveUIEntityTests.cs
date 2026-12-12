using BlueJay.Common.Addons;
using BlueJay.Core.Container;
using BlueJay.UI.Addons;
using BlueJay.UI.Factories;
using BlueJay.UI.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Moq;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Tests for removing UI entities
  /// </summary>
  public class RemoveUIEntityTests : UITestBase
  {
    [Fact]
    public void RemovingAChildDetachesItAndDisposesItsTextTexture()
    {
      var root = Provider.AddContainer(TextStyle());
      var text = Provider.AddText("Hi", parent: root);
      Layout();
      var texture = Renderer.TextCalls.Last().Texture;

      Provider.RemoveUIEntity(text);

      Assert.Empty(root.GetAddon<LineageAddon>().Children);
      texture.Verify(x => x.Dispose(), Times.Once());
      Assert.Equal("-- Container", Provider.GetUIDebugStructureString());
    }

    [Fact]
    public void RemovingAParentRemovesItsChildrenAndBackground()
    {
      var patch = new Mock<ITexture2DContainer>();
      patch.Setup(x => x.Width).Returns(9);
      patch.Setup(x => x.Height).Returns(9);
      var root = Provider.AddContainer(new Style() { NinePatch = new BlueJay.Core.NinePatch(patch.Object), Height = 10, TextureFont = "Default" });
      Provider.AddText("Hi", parent: root);
      Layout();
      var background = Assert.Single(Renderer.BackgroundCalls).Texture;
      var text = Renderer.TextCalls.Last().Texture;

      Provider.RemoveUIEntity(root);

      Assert.Empty(Provider.GetUIDebugStructureString());
      background.Verify(x => x.Dispose(), Times.Once());
      text.Verify(x => x.Dispose(), Times.Once());
    }

    [Fact]
    public void ContentTexturesAreNotDisposed()
    {
      var texture = new Mock<ITexture2DContainer>();
      texture.Setup(x => x.Width).Returns(16);
      texture.Setup(x => x.Height).Returns(16);
      Game.Content.Add("Icon", texture.Object);

      var icon = Provider.AddUITexture(new UITextureOptions("Icon"));
      Layout();
      Provider.RemoveUIEntity(icon);

      texture.Verify(x => x.Dispose(), Times.Never());
    }

    [Fact]
    public void RemovingTheFocusedEntityClearsFocus()
    {
      var root = Provider.AddContainer();
      var service = Provider.GetRequiredService<UIService>();
      service.FocusedEntity = root;

      Provider.RemoveUIEntity(root);

      Assert.Null(service.FocusedEntity);
    }
  }
}
