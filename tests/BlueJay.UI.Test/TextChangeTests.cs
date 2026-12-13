using BlueJay.Component.System.Interfaces;
using BlueJay.UI.Addons;
using BlueJay.UI.Factories;
using BlueJay.UI.Layout;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Tests for changing text with <see cref="IUIEntityFactory.SetText"/>: when the element keeps its size only the text is
  /// refitted, otherwise its tree is laid out
  /// </summary>
  public class TextChangeTests : UITestBase
  {
    private UILayoutService LayoutService => Provider.GetRequiredService<UILayoutService>();

    private IUIEntityFactory Factory => Provider.GetRequiredService<IUIEntityFactory>();

    private static TextAddon Drawn(IEntity entity) => entity.GetAddon<TextAddon>();

    [Fact]
    public void ATextThatKeepsItsSizeIsRefittedWithoutALayout()
    {
      var root = Provider.AddContainer(new Style() { TextureFont = "Default" });
      var score = Provider.AddText("Score 1", parent: root);
      var other = Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      Layout();

      // Changed without asking for a layout, so it only moves if the tree is laid out
      other.GetAddon<StyleAddon>().Style.Height = 30;
      Factory.SetText(score, "Score 22");
      Assert.False(LayoutService.IsLayoutRequested);
      LayoutService.Update();

      Assert.Equal("Score 22", Drawn(score).DrawText);
      Assert.Equal(10, Bounds(other).Height);
    }

    [Fact]
    public void ARefittedTextIsPlacedLikeALayoutWouldPlaceIt()
    {
      var root = Provider.AddContainer(new Style() { TextureFont = "Default", TextColor = Color.Red, Padding = new Padding(4) });
      var text = Provider.AddText("Hi", new Style() { Padding = new Padding(2), TextAlign = TextAlign.Right }, parent: root);
      Layout();

      Factory.SetText(text, "Hello");
      LayoutService.Update();
      var refitted = (Drawn(text).DrawText, Drawn(text).DrawOffset, Drawn(text).DrawColor, Bounds(text));

      LayoutService.RequestLayout();
      LayoutService.Update();
      Assert.Equal((Drawn(text).DrawText, Drawn(text).DrawOffset, Drawn(text).DrawColor, Bounds(text)), refitted);
    }

    [Fact]
    public void ATextThatWrapsToMoreLinesLaysOutItsTree()
    {
      var root = Provider.AddContainer(new Style() { TextureFont = "Default", Width = 50 });
      var text = Provider.AddText("Short", parent: root);
      Layout();
      Assert.Equal(8, Bounds(root).Height);

      Factory.SetText(text, "Much longer text");
      Tick(2);

      Assert.Equal("Much\nlonger\ntext", Drawn(text).DrawText);
      Assert.Equal(24, Bounds(root).Height);
    }

    [Fact]
    public void ATextInAFixedHeightElementNeverNeedsALayout()
    {
      var root = Provider.AddContainer(new Style() { TextureFont = "Default", Width = 50 });
      var text = Provider.AddText("Short", new Style() { Height = 8 }, parent: root);
      Layout();

      Factory.SetText(text, "Much longer text");
      Assert.False(LayoutService.IsLayoutRequested);
      LayoutService.Update();

      Assert.Equal("Much\nlonger\ntext", Drawn(text).DrawText);
      Assert.Equal(8, Bounds(text).Height);
    }

    [Fact]
    public void ATextChangedBeforeItsFirstLayoutIsLaidOut()
    {
      var root = Provider.AddContainer(new Style() { TextureFont = "Default" });
      Layout();
      var text = Provider.AddText("One", parent: root);

      Factory.SetText(text, "Two");
      Tick(2);

      Assert.Equal("Two", Drawn(text).DrawText);
      Assert.Equal(8, Bounds(root).Height);
    }

    [Fact]
    public void SettingTheSameTextDoesNothing()
    {
      var text = Provider.AddText("Same", TextStyle());
      Layout();

      Factory.SetText(text, "Same");

      Assert.False(LayoutService.IsLayoutRequested);
      Assert.Equal("Same", Drawn(text).DrawText);
    }
  }
}
