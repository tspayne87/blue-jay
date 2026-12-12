using BlueJay.Common.Events.Mouse;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events;
using BlueJay.UI.Events;
using BlueJay.UI.Events.EventListeners;
using BlueJay.UI.Factories;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Tests for the behavior the single layout service added: layout on demand, display:none for inactive elements,
  /// z-order hit testing and hover relayout
  /// </summary>
  public class LayoutServiceTests : UITestBase
  {
    [Fact]
    public void ShowingAnElementLaysOutWithoutAUIUpdateEvent()
    {
      var root = Provider.AddContainer();
      var child = Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      child.Active = false;
      Layout();
      Assert.Equal(0, Bounds(root).Height);

      child.Active = true;
      Tick(2);

      Assert.Equal(new Rectangle(0, 0, 100, 10), Bounds(child));
      Assert.Equal(10, Bounds(root).Height);
    }

    [Fact]
    public void AddingAnElementLaysOutWithoutAUIUpdateEvent()
    {
      var root = Provider.AddContainer();
      Layout();

      Provider.AddContainer(new Style() { Height = 12 }, parent: root);
      Tick(2);

      Assert.Equal(12, Bounds(root).Height);
    }

    [Fact]
    public void InactiveElementsDoNotTakeAGridCell()
    {
      var root = Provider.AddContainer(new Style() { GridColumns = 2 });
      var hidden = Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      var shown = Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      hidden.Active = false;
      Layout();

      Assert.Equal(new Rectangle(0, 0, 50, 10), Bounds(shown));
    }

    [Fact]
    public void TopOffsetKeepsTheGridColumn()
    {
      var root = Provider.AddContainer(new Style() { GridColumns = 2, ColumnGap = new Point(4, 0) });
      Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      var second = Provider.AddContainer(new Style() { Height = 10, TopOffset = 5 }, parent: root);
      Layout();

      Assert.Equal(new Rectangle(52, 5, 48, 10), Bounds(second));
    }

    [Fact]
    public void ClicksGoToTheHighestZIndexFirst()
    {
      Provider.AddEventListener<UIMouseUpEventListener, MouseUpEvent>();
      var root = Provider.AddContainer(new Style() { Height = 50 });
      var top = Provider.AddContainer(new Style() { Position = BlueJay.UI.Position.Absolute, Width = 20, Height = 20, ZIndex = 5 }, parent: root);
      var below = Provider.AddContainer(new Style() { Position = BlueJay.UI.Position.Absolute, Width = 20, Height = 20 }, parent: root);
      Layout();

      IEntity? focused = null;
      Provider.AddEventListener<FocusEvent>(x => { focused = top; return true; }, top);
      Provider.AddEventListener<FocusEvent>(x => { focused = below; return true; }, below);

      Events.DispatchEvent(new MouseUpEvent() { Position = new Point(5, 5) });
      Tick(2);

      // Below comes later in tree order, so without z-order it would win
      Assert.Same(top, focused);
    }

    [Fact]
    public void RemovedElementsAreNotHitBeforeTheNextLayout()
    {
      Provider.AddEventListener<UIMouseUpEventListener, MouseUpEvent>();
      var root = Provider.AddContainer(new Style() { Height = 50 });
      var child = Provider.AddContainer(new Style() { Height = 20 }, parent: root);
      Layout();

      var childFocus = 0;
      var rootFocus = 0;
      Provider.AddEventListener<FocusEvent>(x => { childFocus++; return true; }, child);
      Provider.AddEventListener<FocusEvent>(x => { rootFocus++; return true; }, root);

      Provider.RemoveUIEntity(child);
      Events.DispatchEvent(new MouseUpEvent() { Position = new Point(5, 5) });
      Tick(2);

      Assert.Equal(0, childFocus);
      Assert.Equal(1, rootFocus);
    }

    [Fact]
    public void HoverStylesAreLaidOut()
    {
      Provider.AddEventListener<UIMouseMoveEventListener, MouseMoveEvent>();
      var root = Provider.AddContainer(new Style() { Height = 10 }, new ChildStyle() { Height = 30 });
      Layout();
      Assert.Equal(10, Bounds(root).Height);

      Events.DispatchEvent(new MouseMoveEvent() { Position = new Point(5, 5) });
      Tick(3);
      Assert.Equal(30, Bounds(root).Height);

      Events.DispatchEvent(new MouseMoveEvent() { Position = new Point(5, 80) });
      Tick(3);
      Assert.Equal(10, Bounds(root).Height);
    }
  }
}
