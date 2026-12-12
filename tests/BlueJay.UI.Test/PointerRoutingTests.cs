using BlueJay.Common.Events.Mouse;
using BlueJay.Common.Events.Touch;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events;
using BlueJay.UI.Events;
using BlueJay.UI.Events.EventListeners;
using BlueJay.UI.Factories;
using BlueJay.UI.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Tests for pointer events bubbling to parents, pointer capture and clicks
  /// </summary>
  public class PointerRoutingTests : UITestBase
  {
    /// <summary>
    /// A 100 wide root holding a 20 high child at the top, with room below the child that is only the root
    /// </summary>
    private (IEntity Root, IEntity Child) Tree()
    {
      Provider.AddEventListener<UIMouseDownEventListener, MouseDownEvent>();
      Provider.AddEventListener<UIMouseMoveEventListener, MouseMoveEvent>();
      Provider.AddEventListener<UIMouseUpEventListener, MouseUpEvent>();
      var root = Provider.AddContainer(new Style() { Height = 60 });
      var child = Provider.AddContainer(new Style() { Height = 20 }, parent: root);
      Layout();
      return (root, child);
    }

    private UIService Service => Provider.GetRequiredService<UIService>();

    private void Press(int x, int y) { Events.DispatchEvent(new MouseDownEvent() { Position = new Point(x, y) }); Tick(2); }
    private void Move(int x, int y) { Events.DispatchEvent(new MouseMoveEvent() { Position = new Point(x, y) }); Tick(2); }
    private void Release(int x, int y) { Events.DispatchEvent(new MouseUpEvent() { Position = new Point(x, y) }); Tick(2); }

    [Fact]
    public void EventsBubbleFromTheChildToItsParents()
    {
      var (root, child) = Tree();
      var calls = new List<string>();
      Provider.AddEventListener<MouseDownEvent>(x => { calls.Add("child"); return true; }, child);
      Provider.AddEventListener<MouseDownEvent>(x => { calls.Add("root"); return true; }, root);

      Press(5, 5);

      Assert.Equal(new[] { "child", "root" }, calls);
    }

    [Fact]
    public void ReturningFalseStopsTheBubble()
    {
      var (root, child) = Tree();
      var rootSelects = 0;
      Provider.AddEventListener<SelectEvent>(x => false, child);
      Provider.AddEventListener<SelectEvent>(x => { rootSelects++; return true; }, root);

      Press(5, 5);
      Release(5, 5);

      Assert.Equal(0, rootSelects);
    }

    [Fact]
    public void FocusAndBlurDoNotBubble()
    {
      var (root, child) = Tree();
      var rootFocus = 0;
      Provider.AddEventListener<FocusEvent>(x => { rootFocus++; return true; }, root);

      Press(5, 5);
      Release(5, 5);

      Assert.Same(child, Service.FocusedEntity);
      Assert.Equal(0, rootFocus);
    }

    [Fact]
    public void ThePressedElementGetsMovesAndTheReleaseAfterThePointerLeaves()
    {
      var (_, child) = Tree();
      var moves = 0;
      var releases = 0;
      Provider.AddEventListener<MouseMoveEvent>(x => { moves++; return true; }, child);
      Provider.AddEventListener<MouseUpEvent>(x => { releases++; return true; }, child);

      Press(5, 5);
      Assert.Same(child, Service.PointerCapture);
      Move(5, 50);
      Move(5, 500);
      Release(5, 500);

      Assert.Equal(2, moves);
      Assert.Equal(1, releases);
      Assert.Null(Service.PointerCapture);

      // Once released, moves follow the pointer again
      Move(5, 50);
      Assert.Equal(2, moves);
    }

    [Fact]
    public void HoverFollowsThePointerWhileCaptured()
    {
      var (_, child) = Tree();
      Press(5, 5);
      Move(5, 50);

      Assert.False(child.GetAddon<BlueJay.UI.Addons.StyleAddon>().Hovering);
    }

    [Fact]
    public void ReleasingOnAnotherElementDoesNotClick()
    {
      var (root, child) = Tree();
      var selects = new List<IEntity?>();
      Provider.AddEventListener<SelectEvent>((x, t) => { selects.Add(t as IEntity); return true; }, child);
      Provider.AddEventListener<SelectEvent>((x, t) => { selects.Add(t as IEntity); return true; }, root);

      Press(5, 5);
      Release(5, 50);
      Assert.Empty(selects);
      Assert.Null(Service.FocusedEntity);

      // Pressing the root and releasing on its child is still a click on the root
      Press(5, 50);
      Release(5, 5);
      Assert.Equal(new IEntity?[] { root }, selects);
      Assert.Same(root, Service.FocusedEntity);
    }

    [Fact]
    public void ClickingElsewhereBlursTheFocusedElement()
    {
      var (_, child) = Tree();
      var blurs = 0;
      Provider.AddEventListener<BlurEvent>(x => { blurs++; return true; }, child);

      Press(5, 5);
      Release(5, 5);
      Press(5, 500);
      Release(5, 500);

      Assert.Equal(1, blurs);
      Assert.Null(Service.FocusedEntity);
    }

    [Fact]
    public void APressHandlerCanHandTheCaptureToItsParent()
    {
      var (root, child) = Tree();
      Provider.AddEventListener<MouseDownEvent>(x => { Service.CapturePointer(root); return true; }, child);

      Press(5, 5);

      Assert.Same(root, Service.PointerCapture);
    }

    [Fact]
    public void RemovingOrHidingTheCapturedElementReleasesTheCapture()
    {
      var (root, child) = Tree();
      Press(5, 5);
      Provider.RemoveUIEntity(child);
      Assert.Null(Service.PointerCapture);

      var other = Provider.AddContainer(new Style() { Height = 20 }, parent: root);
      Layout();
      var rootMoves = 0;
      Provider.AddEventListener<MouseMoveEvent>(x => { rootMoves++; return true; }, root);
      Press(5, 5);
      other.Active = false;
      Move(5, 50);

      // The hidden element lost the capture, so the move went to the element under the pointer
      Assert.Null(Service.PointerCapture);
      Assert.Equal(1, rootMoves);
    }

    [Fact]
    public void ASecondTouchDoesNotStealTheCapture()
    {
      Provider.AddEventListener<UITouchDownEventListener, TouchDownEvent>();
      Provider.AddEventListener<UITouchUpEventListener, TouchUpEvent>();
      var root = Provider.AddContainer(new Style() { Height = 60 });
      Layout();

      Events.DispatchEvent(new TouchDownEvent() { Id = 1, Position = new Vector2(5, 5) });
      Tick(2);
      Events.DispatchEvent(new TouchUpEvent() { Id = 2, Position = new Vector2(5, 500) });
      Tick(2);

      Assert.Same(root, Service.PointerCapture);
    }

    [Fact]
    public void TouchAndMouseGiveTheSameEvents()
    {
      List<string> Record(Action tap)
      {
        var calls = new List<string>();
        var (root, child) = (Provider.AddContainer(new Style() { Height = 60 }), (IEntity?)null);
        child = Provider.AddContainer(new Style() { Height = 20 }, parent: root);
        Layout();
        Provider.AddEventListener<SelectEvent>(x => { calls.Add("select"); return true; }, child);
        Provider.AddEventListener<FocusEvent>(x => { calls.Add("focus"); return true; }, child);
        Provider.AddEventListener<SelectEvent>(x => { calls.Add("root select"); return true; }, root);
        tap();
        Provider.RemoveUIEntity(root);
        Service.FocusedEntity = null;
        return calls;
      }

      Provider.AddEventListener<UIMouseDownEventListener, MouseDownEvent>();
      Provider.AddEventListener<UIMouseUpEventListener, MouseUpEvent>();
      Provider.AddEventListener<UITouchDownEventListener, TouchDownEvent>();
      Provider.AddEventListener<UITouchUpEventListener, TouchUpEvent>();

      var mouse = Record(() => { Press(5, 5); Release(5, 5); });
      var touch = Record(() =>
      {
        Events.DispatchEvent(new TouchDownEvent() { Position = new Vector2(5, 5) });
        Tick(2);
        Events.DispatchEvent(new TouchUpEvent() { Position = new Vector2(5, 5) });
        Tick(2);
      });

      Assert.Equal(new[] { "select", "root select", "focus" }, mouse);
      Assert.Equal(mouse, touch);
    }

    [Fact]
    public void ATouchOnTheUIIsNotPassedToTheGame()
    {
      Provider.AddEventListener<UITouchDownEventListener, TouchDownEvent>();
      Provider.AddContainer(new Style() { Height = 20 });
      Layout();
      var game = 0;
      // A null target listens to the raw input only, a listener with no target at all also sees the copies sent to elements
      Provider.AddEventListener<TouchDownEvent>(x => { game++; return true; }, (object?)null);

      Events.DispatchEvent(new TouchDownEvent() { Position = new Vector2(5, 5) });
      Tick(2);
      Events.DispatchEvent(new TouchDownEvent() { Position = new Vector2(5, 500) });
      Tick(2);

      Assert.Equal(1, game);
    }
  }
}
