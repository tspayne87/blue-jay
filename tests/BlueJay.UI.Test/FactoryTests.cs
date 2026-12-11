using BlueJay.Common.Addons;
using BlueJay.Core.Container;
using BlueJay.UI.Addons;
using BlueJay.UI.Factories;
using Microsoft.Xna.Framework;
using Moq;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Tests for the UI element factories
  /// </summary>
  public class FactoryTests : UITestBase
  {
    [Fact]
    public void EveryFactoryOverloadTintsWhite()
    {
      var container = Provider.AddContainer();
      var existingContainer = Provider.AddContainer(new BlueJay.Component.System.Entity(Events));
      var text = Provider.AddText("a");
      var existingText = Provider.AddText(new BlueJay.Component.System.Entity(Events), "b");

      Assert.Equal(Color.White, container.GetAddon<ColorAddon>().Color);
      Assert.Equal(Color.White, existingContainer.GetAddon<ColorAddon>().Color);
      Assert.Equal(Color.White, text.GetAddon<ColorAddon>().Color);
      Assert.Equal(Color.White, existingText.GetAddon<ColorAddon>().Color);
    }

    [Fact]
    public void ChildrenStartInactiveUnderAnInactiveParent()
    {
      var root = Provider.AddContainer();
      root.Active = false;
      var child = Provider.AddText("a", parent: root);

      Assert.False(child.Active);
      Assert.Same(root, child.GetAddon<LineageAddon>().Parent);
    }

    [Fact]
    public void UITextureIsSizedToOneFrameAndLeavesTheCallersStyleAlone()
    {
      var texture = new Mock<ITexture2DContainer>();
      texture.Setup(x => x.Width).Returns(64);
      texture.Setup(x => x.Height).Returns(32);
      Game.Content.Add("Sheet", texture.Object);

      var style = new Style() { BackgroundColor = Color.Red, LeftOffset = 3 };
      var entity = Provider.AddUITexture(new UITextureOptions("Sheet") { Columns = 4, Rows = 2 }, style);

      var sa = entity.GetAddon<StyleAddon>();
      Assert.Equal(16, sa.Style.Width);
      Assert.Equal(16, sa.Style.Height);
      Assert.Null(sa.Style.BackgroundColor);
      Assert.Equal(3, sa.Style.LeftOffset);

      Assert.Null(style.Width);
      Assert.Equal(Color.Red, style.BackgroundColor);
    }
  }
}
