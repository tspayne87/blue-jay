using BlueJay.Common.Addons;
using BlueJay.Common.Events.Mouse;
using BlueJay.Component.System;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events;
using BlueJay.UI.Addons;
using BlueJay.UI.Events;
using BlueJay.UI.Events.EventListeners;
using BlueJay.UI.Factories;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Tests for hover tracking: the element under the mouse and its ancestors are hovered, the rest are not
  /// </summary>
  public class HoverTests : UITestBase
  {
    /// <summary>
    /// A 60 high root holding two 20 high children, one under the other, with room below them that is only the root
    /// </summary>
    private (IEntity Root, IEntity First, IEntity Second) Tree(ChildStyle? hover = null)
    {
      Provider.AddEventListener<UIMouseMoveEventListener, MouseMoveEvent>();
      var root = Provider.AddContainer(new Style() { Height = 60 });
      var first = Provider.AddContainer(new Style() { Height = 20 }, hover, parent: root);
      var second = Provider.AddContainer(new Style() { Height = 20 }, parent: root);
      Layout();
      return (root, first, second);
    }

    private void Move(int x, int y) { Events.DispatchEvent(new MouseMoveEvent() { Position = new Point(x, y) }); Tick(2); }

    private static bool Hovering(IEntity entity) => entity.GetAddon<StyleAddon>().Hovering;

    private List<string> Record(params (string Name, IEntity Entity)[] entities)
    {
      var log = new List<string>();
      foreach (var (name, entity) in entities)
      {
        Provider.AddEventListener<MouseEnterEvent>(x => { log.Add($"enter {name}"); return true; }, entity);
        Provider.AddEventListener<MouseLeaveEvent>(x => { log.Add($"leave {name}"); return true; }, entity);
      }
      return log;
    }

    [Fact]
    public void MovingToASiblingLeavesOnlyTheElementThatWasLeft()
    {
      var (root, first, second) = Tree();
      var log = Record(("root", root), ("first", first), ("second", second));

      Move(5, 5);
      Assert.Equal(new[] { "enter first", "enter root" }, log);

      log.Clear();
      Move(5, 25);
      Assert.Equal(new[] { "leave first", "enter second" }, log);
      Assert.True(Hovering(root));
      Assert.False(Hovering(first));
      Assert.True(Hovering(second));

      log.Clear();
      Move(5, 95);
      Assert.Equal(new[] { "leave second", "leave root" }, log);
      Assert.False(Hovering(root));
    }

    [Fact]
    public void ARemovedElementIsNotSentAMouseLeave()
    {
      var (root, first, _) = Tree();
      var log = Record(("first", first));

      Move(5, 5);
      Provider.RemoveUIEntity(first);
      log.Clear();

      Move(5, 95);
      Assert.Empty(log);
      Assert.False(Hovering(root));
    }

    [Fact]
    public void AHiddenElementIsLeftOnTheNextMove()
    {
      var (_, first, _) = Tree();
      var log = Record(("first", first));

      Move(5, 5);
      first.Active = false;
      Layout();
      log.Clear();

      Move(5, 5);
      Assert.Equal(new[] { "leave first" }, log);
      Assert.False(Hovering(first));
    }

    [Fact]
    public void HoveringElementsWithoutAHoverStyleDoesNotLayOutAgain()
    {
      var (root, _, _) = Tree();
      var ba = root.GetAddon<BoundsAddon>();
      ba.Bounds = new Rectangle(1, 2, 3, 4); // Layout would put the real bounds back if it ran
      root.Update(ba);

      Move(5, 25);
      Move(5, 95);

      Assert.Equal(new Rectangle(1, 2, 3, 4), Bounds(root));
    }

    [Fact]
    public void HoveringAnElementWithAHoverStyleLaysOutAgain()
    {
      var (root, first, _) = Tree(new ChildStyle() { Height = 30 });

      Move(5, 5);
      Assert.Equal(30, Bounds(first).Height);

      Move(5, 95);
      Assert.Equal(20, Bounds(first).Height);
    }
  }
}
