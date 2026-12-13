using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Events;
using BlueJay.UI.Addons;
using BlueJay.UI.Events;
using BlueJay.UI.Factories;
using BlueJay.UI.Layout;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Tests for laying out only the tree that changed: element trees do not affect each other, so a request that names an
  /// element lays out that element's tree and leaves the others alone
  /// </summary>
  public class PartialLayoutTests : UITestBase
  {
    private UILayoutService LayoutService => Provider.GetRequiredService<UILayoutService>();

    [Fact]
    public void OnlyTheChangedTreeIsLaidOut()
    {
      var (first, firstChild) = AddTree(10);
      var (second, secondChild) = AddTree(10);
      Layout();

      // Changing a style without asking for a layout shows which trees the next layout touched
      StyleOf(firstChild).Height = 20;
      StyleOf(secondChild).Height = 30;
      LayoutService.RequestLayout(firstChild);
      LayoutService.Update();

      Assert.Equal(20, Bounds(first).Height);
      Assert.Equal(10, Bounds(second).Height);

      // A request without an element still lays out every tree
      LayoutService.RequestLayout();
      LayoutService.Update();
      Assert.Equal(30, Bounds(second).Height);
    }

    [Fact]
    public void AUIUpdateEventWithAnElementLaysOutOnlyItsTree()
    {
      var (first, firstChild) = AddTree(10);
      var (second, secondChild) = AddTree(10);
      Layout();

      StyleOf(firstChild).Height = 20;
      StyleOf(secondChild).Height = 30;
      Events.DispatchEvent(new UIUpdateEvent() { Size = new Size(ScreenSize, ScreenSize), Element = firstChild });
      Tick(3);

      Assert.Equal(20, Bounds(first).Height);
      Assert.Equal(10, Bounds(second).Height);
    }

    [Fact]
    public void ANewSizeLaysOutEveryTree()
    {
      var (first, firstChild) = AddTree(10);
      var (second, _) = AddTree(10);
      Layout();

      Events.DispatchEvent(new UIUpdateEvent() { Size = new Size(60, ScreenSize), Element = firstChild });
      Tick(3);

      Assert.Equal(60, Bounds(first).Width);
      Assert.Equal(60, Bounds(second).Width);
    }

    [Fact]
    public void ALayoutOfOneTreeKeepsTheDrawOrderOfAllTrees()
    {
      var (_, firstChild) = AddTree(10);
      var second = Provider.AddContainer(new Style() { Height = 50 });
      Provider.AddContainer(new Style() { Height = 10, ZIndex = 2 }, parent: second);
      Provider.AddContainer(new Style() { Height = 10 }, parent: second);
      var (_, thirdChild) = AddTree(10);
      Layout();
      var full = LayoutService.DrawOrder.ToList();

      LayoutService.RequestLayout(firstChild);
      LayoutService.Update();
      Assert.Equal(full, LayoutService.DrawOrder);

      LayoutService.RequestLayout(thirdChild);
      LayoutService.Update();
      Assert.Equal(full, LayoutService.DrawOrder);
    }

    [Fact]
    public void AnElementAddedToOneTreeIsPlacedInTheDrawOrderOfAllTrees()
    {
      var (first, _) = AddTree(10);
      var (second, _) = AddTree(10);
      Layout();

      var added = Provider.AddContainer(new Style() { Height = 5 }, parent: first);
      Tick(2);

      var order = LayoutService.DrawOrder.ToList();
      Assert.True(order.IndexOf(added) > order.IndexOf(first));
      Assert.True(order.IndexOf(added) < order.IndexOf(second));
      Assert.Equal(15, Bounds(first).Height);
    }

    [Fact]
    public void APartialLayoutMatchesAFullLayout()
    {
      var texts = new List<IEntity>();
      for (var tree = 0; tree < 3; ++tree)
      {
        var root = Provider.AddContainer(new Style() { TextureFont = "Default", Padding = new Padding(2), GridColumns = 2 });
        for (var i = 0; i < 4; ++i)
        {
          var cell = Provider.AddContainer(new Style() { Padding = new Padding(1) }, parent: root);
          texts.Add(Provider.AddText($"Cell {i}", parent: cell));
        }
      }
      Layout();

      // A longer text wraps and makes its tree taller
      var ta = texts[5].GetAddon<TextAddon>();
      ta.Text = "A much longer text that wraps";
      texts[5].Update(ta);
      LayoutService.RequestLayout(texts[5]);
      LayoutService.Update();
      var partial = Snapshot();

      LayoutService.RequestLayout();
      LayoutService.Update();
      Assert.Equal(Snapshot(), partial);
    }

    [Fact]
    public void AHiddenTreeIsDroppedAndLaidOutAgainWhenShown()
    {
      var (first, _) = AddTree(10);
      var (second, secondChild) = AddTree(10);
      Layout();

      second.Active = false;
      Tick(2);
      Assert.DoesNotContain(second, LayoutService.DrawOrder);
      Assert.Contains(first, LayoutService.DrawOrder);

      StyleOf(secondChild).Height = 25;
      second.Active = true;
      Tick(2);
      Assert.Contains(second, LayoutService.DrawOrder);
      Assert.Equal(25, Bounds(second).Height);
    }

    [Fact]
    public void ARemovedTreeLeavesTheDrawOrder()
    {
      var (first, _) = AddTree(10);
      var (second, secondChild) = AddTree(10);
      Layout();

      Provider.RemoveUIEntity(second);
      Tick(2);

      Assert.DoesNotContain(second, LayoutService.DrawOrder);
      Assert.DoesNotContain(secondChild, LayoutService.DrawOrder);
      Assert.Equal(new[] { first }, LayoutService.DrawOrder.Where(x => x == first || x == second));
    }

    [Fact]
    public void RemovingAChildLaysOutItsTree()
    {
      var (first, firstChild) = AddTree(10);
      Provider.AddContainer(new Style() { Height = 10 }, parent: first);
      Layout();
      Assert.Equal(20, Bounds(first).Height);

      Provider.RemoveUIEntity(firstChild);
      Tick(2);
      Assert.Equal(10, Bounds(first).Height);
    }

    /// <summary>
    /// Adds a root with one child of the given height, the root takes its height from the child
    /// </summary>
    private (IEntity Root, IEntity Child) AddTree(int childHeight)
    {
      var root = Provider.AddContainer();
      var child = Provider.AddContainer(new Style() { Height = childHeight }, parent: root);
      return (root, child);
    }

    /// <summary>
    /// The style of an element, changing it does not ask for a layout
    /// </summary>
    private static Style StyleOf(IEntity entity) => entity.GetAddon<StyleAddon>().Style;

    /// <summary>
    /// Every laid out element with its bounds and position, in draw order
    /// </summary>
    private List<(long Id, Rectangle Bounds, Vector2 Position)> Snapshot()
      => LayoutService.DrawOrder.Select(x => (x.Id, Bounds(x), Position(x))).ToList();
  }
}
