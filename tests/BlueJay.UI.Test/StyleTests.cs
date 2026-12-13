using BlueJay.UI.Addons;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Tests for styles, hover styles and padding
  /// </summary>
  public class StyleTests
  {
    [Fact]
    public void ReplacingTheBaseStyleRepointsTheHoverStyle()
    {
      var hover = new ChildStyle();
      var addon = new StyleAddon(new Style(), hover);
      var replacement = new Style();

      addon.Style = replacement;

      Assert.Same(replacement, hover.Parent);
    }

    [Fact]
    public void ElementsWithoutAHoverStyleShowTheirBaseStyleWhileHovered()
    {
      var style = new Style();
      var addon = new StyleAddon(style) { Hovering = true };

      Assert.Null(addon.HoverStyle);
      Assert.Same(style, addon.CurrentStyle);

      addon.Style = new Style(); // Replacing the base style works without a hover style
      Assert.Same(addon.Style, addon.CurrentStyle);
    }

    [Fact]
    public void ReplacingTheBaseStyleRepointsTheLinkFurtherUpTheChain()
    {
      var original = new Style();
      var middle = new ChildStyle();
      var hover = new ChildStyle();
      var addon = new StyleAddon(original, hover);
      hover.Parent = middle;
      middle.Parent = original;

      var replacement = new Style();
      addon.Style = replacement; // Used to loop forever when the base style was not the hover style's direct parent

      Assert.Same(middle, hover.Parent);
      Assert.Same(replacement, middle.Parent);
    }

    [Fact]
    public void HoverGridValuesDoNotChangeTheBaseStyle()
    {
      var baseStyle = new Style() { GridColumns = 2, ColumnGap = new Point(3) };
      var hover = new ChildStyle() { Parent = baseStyle };

      Assert.Equal(2, hover.GridColumns);
      Assert.Equal(new Point(3), hover.ColumnGap);

      hover.GridColumns = 4;
      hover.ColumnSpan = 2;
      hover.ColumnOffset = 1;
      hover.ColumnGap = new Point(9);

      Assert.Equal(4, hover.GridColumns);
      Assert.Equal(2, baseStyle.GridColumns);
      Assert.Equal(1, baseStyle.ColumnSpan);
      Assert.Equal(0, baseStyle.ColumnOffset);
      Assert.Equal(new Point(3), baseStyle.ColumnGap);
    }

    [Fact]
    public void HoverStylesKeepTheBaseZIndexAndOverflow()
    {
      var hover = new ChildStyle() { Parent = new Style() { ZIndex = 5, Overflow = Overflow.Hidden } };
      Assert.Equal(5, hover.ZIndex);
      Assert.Equal(Overflow.Hidden, hover.Overflow);

      hover.ZIndex = 9;
      Assert.Equal(9, hover.ZIndex);
      Assert.Equal(5, hover.Parent!.ZIndex);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void OnlyColorChangesSkipTheLayout(bool colorOnly, bool expected)
    {
      var style = new Style() { Height = 10, TextColor = Color.Black };
      var hover = new ChildStyle() { Parent = style, TextColor = Color.Red, BackgroundColor = Color.Gray };
      if (!colorOnly)
        hover.Padding = new Padding(2);

      Assert.Equal(expected, BlueJay.UI.Layout.UILayoutService.ChangesLayout(style, hover));
    }

    [Fact]
    public void CircularParentsThrow()
    {
      var a = new Style();
      var b = new Style() { Parent = a };

      Assert.Throws<ArgumentException>(() => a.Parent = b);
      Assert.Null(a.Parent);
    }

    [Fact]
    public void MergeCopiesSetValuesOnly()
    {
      var target = new Style() { Width = 10, Height = 20 };
      target.Merge(new Style() { Height = 5, Overflow = Overflow.Hidden, GridColumns = 3 });

      Assert.Equal(10, target.Width);
      Assert.Equal(5, target.Height);
      Assert.Equal(Overflow.Hidden, target.Overflow);
      Assert.Equal(3, target.GridColumns);
    }

    [Fact]
    public void PaddingFollowsCssShorthandOrder()
    {
      Assert.Equal(new Padding(1, 2, 1, 2), new Padding(1, 2));
      Assert.Equal(new Padding(1, 2, 3, 2), new Padding(1, 2, 3));
      Assert.Equal(new Padding(1, 2, 1, 2), new Padding(new Point(1, 2)));
      Assert.Equal(new Padding(1, 2, 1, 2), new Padding(new Vector2(1, 2)));
      Assert.Equal(new Padding(1, 2, 3, 2), new Padding(new Vector3(1, 2, 3)));
      Assert.Equal(new Padding(1, 2, 3, 4), new Padding(new Vector4(1, 2, 3, 4)));
      Assert.Equal(new Padding(0), Padding.Zero);
    }

    [Fact]
    public void PaddingShrinksBounds()
    {
      var padding = new Padding(1, 2, 3, 4);
      Assert.Equal(new Rectangle(14, 21, 94, 196), padding.Shrink(new Rectangle(10, 20, 100, 200)));
      Assert.Equal(4, padding.TopBottom);
      Assert.Equal(6, padding.LeftRight);
    }
  }
}
