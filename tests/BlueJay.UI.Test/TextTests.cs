using BlueJay.Common.Events.Mouse;
using BlueJay.Events;
using BlueJay.UI.Events.EventListeners;
using BlueJay.UI.Factories;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Tests for text layout and rendering, the test font draws every character 8 pixels wide and 8 tall
  /// </summary>
  public class TextTests : UITestBase
  {
    [Fact]
    public void TextIsSizedToItsContentAndCentered()
    {
      var text = Provider.AddText("Hello", TextStyle());
      Layout();

      Assert.Equal(new Rectangle(0, 0, 100, 8), Bounds(text));
      var call = Assert.Single(Renderer.TextCalls);
      Assert.Equal("Hello", call.Text);
      Assert.Equal(Color.Black, call.Color);
      Assert.Equal(new Vector2(30, 0), call.Position);
      Assert.Equal((100, 8), (call.Width, call.Height));
    }

    [Theory]
    [InlineData(TextAlign.Left, 0)]
    [InlineData(TextAlign.Center, 30)]
    [InlineData(TextAlign.Right, 60)]
    public void TextAlignMovesTheText(TextAlign align, int x)
    {
      var style = TextStyle();
      style.TextAlign = align;
      Provider.AddText("Hello", style);
      Layout();

      Assert.Equal(x, Renderer.TextCalls.Last().Position.X);
    }

    [Fact]
    public void TextWrapsToTheWidth()
    {
      var root = Provider.AddContainer(new Style() { Width = 40, TextureFont = "Default" });
      var text = Provider.AddText("aaaa bbbb", parent: root);
      Layout();

      Assert.Equal("aaaa\nbbbb", Renderer.TextCalls.Last().Text);
      Assert.Equal(16, Bounds(text).Height);
    }

    [Fact]
    public void TextWithAFixedHeightIsRendered()
    {
      var style = TextStyle();
      style.Height = 20;
      var text = Provider.AddText("Hello", style);
      Layout();

      Assert.Equal(20, Bounds(text).Height);
      var call = Assert.Single(Renderer.TextCalls);
      Assert.Equal(20, call.Height);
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
      Assert.Equal(new Vector2(30, 4), Renderer.TextCalls.Last().Position);
    }

    [Fact]
    public void PaddingNarrowsTheWrapWidth()
    {
      var style = TextStyle();
      style.Width = 48;
      style.Padding = new Padding(0, 4);
      Provider.AddText("aaaa bbbb", style);
      Layout();

      // 48 - 8 padding leaves 40, so "aaaa bbbb" (72) wraps
      Assert.Equal("aaaa\nbbbb", Renderer.TextCalls.Last().Text);
    }

    [Fact]
    public void TextColorIsInheritedFromTheParent()
    {
      var root = Provider.AddContainer(new Style() { TextColor = Color.Red, TextureFont = "Default" });
      Provider.AddText("Hi", parent: root);
      Layout();

      Assert.Equal(Color.Red, Renderer.TextCalls.Last().Color);
    }

    [Fact]
    public void EmptyTextIsNotRendered()
    {
      var text = Provider.AddText(string.Empty, TextStyle());
      Layout();

      Assert.Empty(Renderer.TextCalls);
      Assert.Equal(0, Bounds(text).Height);
    }

    [Fact]
    public void AMissingFontNamesTheFont()
    {
      Provider.AddText("Hello", new Style() { TextureFont = "Missing" });

      var ex = Assert.Throws<InvalidOperationException>(() => Layout());
      Assert.Contains("Missing", ex.Message);
    }

    [Fact]
    public void HoveringAParentRedrawsTextWithTheHoverColor()
    {
      Provider.AddEventListener<UIMouseMoveEventListener, MouseMoveEvent>();
      var root = Provider.AddContainer(new Style() { TextureFont = "Default" }, new ChildStyle() { TextColor = Color.Red });
      Provider.AddText("Hi", parent: root);
      Layout();
      Assert.Equal(Color.Black, Renderer.TextCalls.Last().Color);

      Events.DispatchEvent(new MouseMoveEvent() { Position = new Point(5, 5) });
      Tick(2);
      Assert.Equal(Color.Red, Renderer.TextCalls.Last().Color);

      var renders = Renderer.TextCalls.Count;
      Events.DispatchEvent(new MouseMoveEvent() { Position = new Point(6, 5) });
      Tick(2);
      Assert.Equal(renders, Renderer.TextCalls.Count); // Still hovering, nothing changed so nothing is redrawn

      Events.DispatchEvent(new MouseMoveEvent() { Position = new Point(500, 500) });
      Tick(2);
      Assert.Equal(Color.Black, Renderer.TextCalls.Last().Color);
    }

    [Fact]
    public void UnchangedTextIsNotRedrawn()
    {
      Provider.AddText("Hello", TextStyle());
      Layout();
      var calls = Renderer.TextCalls.Count;

      Layout();
      Layout(ScreenSize, ScreenSize - 10);
      Assert.Equal(calls, Renderer.TextCalls.Count);
    }

    [Fact]
    public void ChangingTextRedrawsAndDisposesTheOldTexture()
    {
      var text = Provider.AddText("Hello", TextStyle());
      Layout();
      var first = Renderer.TextCalls.Last().Texture;

      var txt = text.GetAddon<BlueJay.UI.Addons.TextAddon>();
      txt.Text = "World";
      text.Update(txt);
      Layout();

      Assert.Equal("World", Renderer.TextCalls.Last().Text);
      first.Verify(x => x.Dispose(), global::Moq.Times.Once());
    }

    [Fact]
    public void ResizingRewrapsTheText()
    {
      // 9 characters of 8 pixels: too wide for 40, fits in 100
      Provider.AddText("aaaa bbbb", TextStyle());
      Layout(40);
      Assert.Equal("aaaa\nbbbb", Renderer.TextCalls.Last().Text);

      Layout(100);
      Assert.Equal("aaaa bbbb", Renderer.TextCalls.Last().Text);

      Layout(40);
      Assert.Equal("aaaa\nbbbb", Renderer.TextCalls.Last().Text);
    }
  }
}
