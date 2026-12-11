using BlueJay.UI.Factories;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Golden tests for the current layout listeners, the safety net for the Tier 3 layout rewrite
  /// </summary>
  public class LayoutTests : UITestBase
  {
    [Fact]
    public void RootTakesTheScreenWidthAndHasNoHeightWhenEmpty()
    {
      var root = Provider.AddContainer();
      Layout();

      Assert.Equal(new Rectangle(0, 0, 100, 0), Bounds(root));
      Assert.Equal(Vector2.Zero, Position(root));
    }

    [Fact]
    public void LeafContainerHeightIsItsPadding()
    {
      var root = Provider.AddContainer(new Style() { Padding = new Padding(5) });
      Layout();

      Assert.Equal(10, Bounds(root).Height);
    }

    [Fact]
    public void GridPlacesChildrenInColumnsAndRowsWithGaps()
    {
      var root = Provider.AddContainer(new Style() { Padding = new Padding(10), GridColumns = 2, ColumnGap = new Point(4, 6) });
      var c1 = Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      var c2 = Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      var c3 = Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      Layout();

      // Content width is 100 - 20 padding = 80, each column is (80 - 4 gap) / 2 = 38
      Assert.Equal(new Rectangle(0, 0, 38, 10), Bounds(c1));
      Assert.Equal(new Rectangle(42, 0, 38, 10), Bounds(c2));
      Assert.Equal(new Rectangle(0, 16, 38, 10), Bounds(c3));

      // Two rows of 10, the 6 pixel row gap and 20 pixels of padding
      Assert.Equal(46, Bounds(root).Height);

      // Screen positions add the parent position and padding
      Assert.Equal(new Vector2(10, 10), Position(c1));
      Assert.Equal(new Vector2(52, 10), Position(c2));
      Assert.Equal(new Vector2(10, 26), Position(c3));
    }

    [Fact]
    public void ColumnSpanAndOffsetMoveChildrenAcrossColumns()
    {
      var root = Provider.AddContainer(new Style() { GridColumns = 4 });
      var wide = Provider.AddContainer(new Style() { Height = 10, ColumnSpan = 3 }, parent: root);
      var offset = Provider.AddContainer(new Style() { Height = 10, ColumnOffset = 1 }, parent: root);
      Layout();

      Assert.Equal(new Rectangle(0, 0, 75, 10), Bounds(wide));
      // Current behavior: the offset pushes the element past the last column, it wraps and the offset is used up by the
      // wrap, so it lands in column 0 of the next row rather than column 1. Revisit in the Tier 3 layout rewrite.
      Assert.Equal(new Rectangle(0, 10, 25, 10), Bounds(offset));
    }

    [Fact]
    public void AbsoluteChildrenDoNotAddToTheParentHeight()
    {
      var root = Provider.AddContainer();
      Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      Provider.AddContainer(new Style() { Height = 50, Position = UI.Position.Absolute }, parent: root);
      Layout();

      Assert.Equal(10, Bounds(root).Height);
    }

    [Fact]
    public void AlignmentCentersAChildInsideItsParent()
    {
      var root = Provider.AddContainer(new Style() { Height = 100 });
      var child = Provider.AddContainer(new Style() { Width = 20, Height = 20, HorizontalAlign = HorizontalAlign.Center, VerticalAlign = VerticalAlign.Center }, parent: root);
      Layout();

      Assert.Equal(new Rectangle(40, 40, 20, 20), Bounds(child));
    }

    [Fact]
    public void AlignmentRightAndBottom()
    {
      var root = Provider.AddContainer(new Style() { Height = 100 });
      var child = Provider.AddContainer(new Style() { Width = 20, Height = 20, HorizontalAlign = HorizontalAlign.Right, VerticalAlign = VerticalAlign.Bottom }, parent: root);
      Layout();

      Assert.Equal(new Rectangle(80, 80, 20, 20), Bounds(child));
    }

    [Fact]
    public void OffsetsOverrideTheGridPosition()
    {
      var root = Provider.AddContainer(new Style() { Height = 100 });
      var child = Provider.AddContainer(new Style() { Width = 20, Height = 20, TopOffset = 7, LeftOffset = 3 }, parent: root);
      Layout();

      Assert.Equal(new Rectangle(3, 7, 20, 20), Bounds(child));
    }

    [Fact]
    public void PercentagesUseTheParentContentSize()
    {
      var root = Provider.AddContainer(new Style() { Height = 80, Padding = new Padding(10) });
      var child = Provider.AddContainer(new Style() { WidthPercentage = 0.5f, HeightPercentage = 0.5f }, parent: root);
      Layout();

      // Content area is 80 x 60
      Assert.Equal(new Rectangle(0, 0, 40, 30), Bounds(child));
    }

    [Fact]
    public void StretchFillsTheHeightTheOtherRowsLeave()
    {
      var root = Provider.AddContainer(new Style() { Height = 100 });
      var c1 = Provider.AddContainer(new Style() { Height = 20 }, parent: root);
      var c2 = Provider.AddContainer(new Style() { HeightTemplate = HeightTemplate.Stretch }, parent: root);
      Layout();

      Assert.Equal(new Rectangle(0, 0, 100, 20), Bounds(c1));
      Assert.Equal(new Rectangle(0, 20, 100, 80), Bounds(c2));
    }

    [Fact]
    public void InactiveChildrenDoNotAddToTheParentHeight()
    {
      var root = Provider.AddContainer();
      Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      var hidden = Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      hidden.Active = false;
      Layout();

      Assert.Equal(10, Bounds(root).Height);
    }

    [Fact]
    public void ResizingTheScreenRunsLayoutAgain()
    {
      var root = Provider.AddContainer();
      Layout(100, 100);
      Assert.Equal(100, Bounds(root).Width);

      Layout(60, 100);
      Assert.Equal(60, Bounds(root).Width);
    }

    [Fact]
    public void DebugStructureStringWithLayout()
    {
      var root = Provider.AddContainer(new Style() { Padding = new Padding(10), GridColumns = 2 });
      Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      Provider.AddText("Hi", TextStyle(), root);
      Layout();

      Assert.Equal(
        string.Join(Environment.NewLine,
          "-- Container | Position: {X:0 Y:0} | Grid Position: {X:0 Y:0} | Bounds: {X:0 Y:0 Width:100 Height:30}",
          "---- Container | Position: {X:10 Y:10} | Grid Position: {X:0 Y:0} | Bounds: {X:0 Y:0 Width:40 Height:10}",
          "---- Text: 'Hi' | Position: {X:50 Y:10} | Grid Position: {X:1 Y:0} | Bounds: {X:40 Y:0 Width:40 Height:8}"),
        Provider.GetUIDebugStructureString(includeLayout: true));
    }

    [Fact]
    public void DebugStructureStringWithoutLayout()
    {
      var root = Provider.AddContainer();
      Provider.AddText("Hi", TextStyle(), root);

      Assert.Equal(string.Join(Environment.NewLine, "-- Container", "---- Text: Hi"), Provider.GetUIDebugStructureString());
    }
  }
}
