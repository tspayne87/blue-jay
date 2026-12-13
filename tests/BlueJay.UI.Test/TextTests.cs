using BlueJay.Common.Addons;
using BlueJay.Common.Events.Mouse;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Core.Containers;
using BlueJay.Events;
using BlueJay.UI.Addons;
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
  /// Tests for text layout and drawing, the test font draws every character 8 pixels wide and 8 tall
  /// </summary>
  public class TextTests : UITestBase
  {
    /// <summary>
    /// What the rendering system will draw for a text entity
    /// </summary>
    private static TextAddon Drawn(IEntity text) => text.GetAddon<TextAddon>();

    [Fact]
    public void TextIsSizedToItsContentAndCentered()
    {
      var text = Provider.AddText("Hello", TextStyle());
      Layout();

      Assert.Equal(new Rectangle(0, 0, 100, 8), Bounds(text));
      Assert.Equal("Hello", Drawn(text).DrawText);
      Assert.Equal(Color.Black, Drawn(text).DrawColor);
      Assert.Equal(new Vector2(30, 0), Drawn(text).DrawOffset);
    }

    [Theory]
    [InlineData(TextAlign.Left, 0)]
    [InlineData(TextAlign.Center, 30)]
    [InlineData(TextAlign.Right, 60)]
    public void TextAlignMovesTheText(TextAlign align, int x)
    {
      var style = TextStyle();
      style.TextAlign = align;
      var text = Provider.AddText("Hello", style);
      Layout();

      Assert.Equal(x, Drawn(text).DrawOffset.X);
    }

    [Fact]
    public void CenteredTextLandsOnWholePixels()
    {
      // 40 pixels of text centered in 99 leaves 29.5 on each side
      var text = Provider.AddText("Hello", TextStyle());
      Layout(99);

      Assert.Equal(MathF.Round(29.5f), Drawn(text).DrawOffset.X);
    }

    [Fact]
    public void TextWrapsToTheWidth()
    {
      var root = Provider.AddContainer(new Style() { Width = 40, TextureFont = "Default" });
      var text = Provider.AddText("aaaa bbbb", parent: root);
      Layout();

      Assert.Equal("aaaa\nbbbb", Drawn(text).DrawText);
      Assert.Equal(16, Bounds(text).Height);
    }

    [Fact]
    public void TextWithAFixedHeightIsDrawn()
    {
      var style = TextStyle();
      style.Height = 20;
      var text = Provider.AddText("Hello", style);
      Layout();

      Assert.Equal(20, Bounds(text).Height);
      Assert.Equal("Hello", Drawn(text).DrawText);
    }

    [Fact]
    public void TextIsDrawnInsideItsPadding()
    {
      var style = TextStyle();
      style.Padding = new Padding(4);
      var text = Provider.AddText("Hello", style);
      Layout();

      // Content width is 92, the 40 pixel string is centered in it after the 4 pixel left padding
      Assert.Equal(16, Bounds(text).Height);
      Assert.Equal(new Vector2(30, 4), Drawn(text).DrawOffset);
    }

    [Fact]
    public void PaddingNarrowsTheWrapWidth()
    {
      var style = TextStyle();
      style.Width = 48;
      style.Padding = new Padding(0, 4);
      var text = Provider.AddText("aaaa bbbb", style);
      Layout();

      // 48 - 8 padding leaves 40, so "aaaa bbbb" (72) wraps
      Assert.Equal("aaaa\nbbbb", Drawn(text).DrawText);
    }

    [Fact]
    public void TextColorIsInheritedFromTheParent()
    {
      var root = Provider.AddContainer(new Style() { TextColor = Color.Red, TextureFont = "Default" });
      var text = Provider.AddText("Hi", parent: root);
      Layout();

      Assert.Equal(Color.Red, Drawn(text).DrawColor);
    }

    [Fact]
    public void EmptyTextIsNotDrawn()
    {
      var text = Provider.AddText(string.Empty, TextStyle());
      Layout();

      Assert.Empty(Drawn(text).DrawText);
      Assert.Equal(0, Bounds(text).Height);
    }

    [Fact]
    public void TextWithoutAFontIsNotDrawn()
    {
      var text = Provider.AddText("Hello", new Style() { Height = 10 });
      Layout();

      Assert.Empty(Drawn(text).DrawText);
    }

    [Fact]
    public void AMissingFontNamesTheFont()
    {
      Provider.AddText("Hello", new Style() { TextureFont = "Missing" });

      var ex = Assert.Throws<InvalidOperationException>(() => Layout());
      Assert.Contains("Missing", ex.Message);
    }

    [Fact]
    public void TextHoldsNoTexture()
    {
      var text = Provider.AddText("Hello", TextStyle());
      Layout();

      Assert.Null(text.GetAddon<TextureAddon>().Texture);
      Assert.Empty(Renderer.BackgroundCalls);
    }

    [Fact]
    public void HoveringAParentChangesTheTextColorWithoutALayout()
    {
      Provider.AddEventListener<UIMouseMoveEventListener, MouseMoveEvent>();
      var root = Provider.AddContainer(new Style() { TextureFont = "Default" }, new ChildStyle() { TextColor = Color.Red });
      var text = Provider.AddText("Hi", parent: root);
      Layout();
      var layout = Provider.GetRequiredService<UILayoutService>();
      Assert.Equal(Color.Black, Drawn(text).DrawColor);

      Events.DispatchEventNow(new MouseMoveEvent() { Position = new Point(5, 5) });
      Assert.Equal(Color.Red, Drawn(text).DrawColor);
      Assert.False(layout.IsLayoutRequested);

      Events.DispatchEventNow(new MouseMoveEvent() { Position = new Point(500, 500) });
      Assert.Equal(Color.Black, Drawn(text).DrawColor);
      Assert.False(layout.IsLayoutRequested);
    }

    [Fact]
    public void AColorOnTheTextItselfWinsOverTheHoveredParent()
    {
      Provider.AddEventListener<UIMouseMoveEventListener, MouseMoveEvent>();
      var root = Provider.AddContainer(new Style() { TextureFont = "Default" }, new ChildStyle() { TextColor = Color.Red });
      var text = Provider.AddText("Hi", new Style() { TextColor = Color.Blue }, parent: root);
      Layout();

      Events.DispatchEventNow(new MouseMoveEvent() { Position = new Point(5, 5) });
      Assert.Equal(Color.Blue, Drawn(text).DrawColor);
    }

    [Fact]
    public void AHoverThatChangesSizeStillLaysOut()
    {
      Provider.AddEventListener<UIMouseMoveEventListener, MouseMoveEvent>();
      var root = Provider.AddContainer(new Style() { TextureFont = "Default" }, new ChildStyle() { Padding = new Padding(4) });
      var text = Provider.AddText("Hi", parent: root);
      Layout();
      var layout = Provider.GetRequiredService<UILayoutService>();

      Events.DispatchEventNow(new MouseMoveEvent() { Position = new Point(5, 5) });
      Assert.True(layout.IsLayoutRequested);

      Tick(2);
      Assert.Equal(16, Bounds(root).Height);
    }

    [Fact]
    public void ChangingTextIsDrawnAfterTheNextLayout()
    {
      var text = Provider.AddText("Hello", TextStyle());
      Layout();

      var txt = text.GetAddon<TextAddon>();
      txt.Text = "World";
      text.Update(txt);
      Layout();

      Assert.Equal("World", Drawn(text).DrawText);
    }

    [Fact]
    public void ResizingRewrapsTheText()
    {
      // 9 characters of 8 pixels: too wide for 40, fits in 100
      var text = Provider.AddText("aaaa bbbb", TextStyle());
      Layout(40);
      Assert.Equal("aaaa\nbbbb", Drawn(text).DrawText);

      Layout(100);
      Assert.Equal("aaaa bbbb", Drawn(text).DrawText);

      Layout(40);
      Assert.Equal("aaaa\nbbbb", Drawn(text).DrawText);
    }

    [Fact]
    public void TheRenderingSystemDrawsTheTextAtItsPlace()
    {
      var root = Provider.AddContainer(new Style() { TextureFont = "Default", TextColor = Color.Red, Padding = new Padding(10) });
      Provider.AddText("Hello", parent: root);
      Layout();

      var batch = new Mock<ISpriteBatchContainer>();
      new UIRenderingSystem(batch.Object, Provider.GetRequiredService<UILayoutService>()).OnDraw();

      // The root's padding moves the text element to 10, 10, and the text is centered in its 80 pixels
      batch.Verify(x => x.DrawString(It.IsAny<TextureFont>(), "Hello", new Vector2(30, 10), Color.Red, 1f), Times.Once());
    }
  }
}
