using BlueJay.Common.Addons;
using BlueJay.Component.System;
using BlueJay.UI.Factories;
using BlueJay.UI.Layout;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Layout only runs when something asks for it: an unchanged UI is never laid out again
  /// </summary>
  public class LayoutRequestTests : UITestBase
  {
    private UILayoutService LayoutService => Provider.GetRequiredService<UILayoutService>();

    [Fact]
    public void AnUnchangedUIIsNotLaidOutAgain()
    {
      var root = Provider.AddContainer(new Style() { Height = 10 });
      Layout();

      // Layout would put the real bounds back if it ran again
      var ba = root.GetAddon<BoundsAddon>();
      ba.Bounds = new Rectangle(1, 2, 3, 4);
      root.Update(ba);
      Tick(3);

      Assert.False(LayoutService.IsLayoutRequested);
      Assert.Equal(new Rectangle(1, 2, 3, 4), Bounds(root));
    }

    [Fact]
    public void HidingAUIElementRequestsALayoutRightAway()
    {
      var root = Provider.AddContainer();
      var child = Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      Layout();

      child.Active = false;
      Assert.True(LayoutService.IsLayoutRequested);

      Tick();
      Assert.Equal(0, Bounds(root).Height);
    }

    [Fact]
    public void ChangesOutsideTheUIDoNotRequestALayout()
    {
      Provider.AddContainer();
      Layout();

      var other = Provider.AddEntity("Game");
      other.Active = false;
      Provider.RemoveEntity(other);

      Assert.False(LayoutService.IsLayoutRequested);
    }

    [Fact]
    public void RemovingAUIEntityThroughTheCoreStopsDrawingItRightAway()
    {
      var root = Provider.AddContainer();
      var child = Provider.AddContainer(new Style() { Height = 10 }, parent: root);
      Layout();
      Assert.Contains(child, LayoutService.DrawOrder);

      Provider.RemoveEntity(child);

      Assert.DoesNotContain(child, LayoutService.DrawOrder);
      Assert.True(LayoutService.IsLayoutRequested);
    }
  }
}
