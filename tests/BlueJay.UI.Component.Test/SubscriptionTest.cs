using BlueJay.Moq;
using BlueJay.UI.Component.Reactivity;
using BlueJay.UI.Component.Test.Components;
using System.Collections;
using System.Reflection;

namespace BlueJay.UI.Component.Test
{
  /// <summary>
  /// Checks that if and for let go of what they watch when the elements around them are rebuilt or removed
  /// </summary>
  public class SubscriptionTest : ComponentTest
  {
    [Fact]
    public void AnIfInsideAForUnsubscribesWhenTheLoopRebuilds()
    {
      var node = _game.Provider.ParseJayTML("<Container for=\"#i in 0..{{Count}}\"><Container if=\"Show > 0\">Item {{#i}}</Container></Container>", typeof(NestedComponent));
      node.GenerateUI();

      var component = node.RootComponent as NestedComponent;
      Assert.NotNull(component);

      component.Count.Value = 2;
      var watchers = ObserverCount(component.Show);

      // Each change of Count rebuilds both items, the old items' ifs must stop watching Show
      for (var i = 0; i < 5; ++i)
      {
        component.Count.Value = 3;
        component.Count.Value = 2;
      }
      Assert.Equal(watchers, ObserverCount(component.Show));

      component.Show.Value = 1;
      AssertHelper.UIEqual(
        "-- Container", "---- Container", "------ Text: Item 0",
        "-- Container", "---- Container", "------ Text: Item 1",
        _game.Provider.GetUIDebugStructureString()
      );
    }

    [Fact]
    public void AForInsideAnIfUnsubscribesWhenTheIfHides()
    {
      var node = _game.Provider.ParseJayTML("<Container if=\"Count > 0\"><Container for=\"#i in 0..{{Show}}\">Item {{#i}}</Container></Container>", typeof(NestedComponent));
      node.GenerateUI();

      var component = node.RootComponent as NestedComponent;
      Assert.NotNull(component);

      var watchers = ObserverCount(component.Show);
      for (var i = 0; i < 5; ++i)
      {
        component.Count.Value = 1;
        component.Count.Value = 0;
      }
      Assert.Equal(watchers, ObserverCount(component.Show));

      component.Count.Value = 1;
      component.Show.Value = 2;
      AssertHelper.UIEqual(
        "-- Container",
        "---- Container", "------ Text: Item 0",
        "---- Container", "------ Text: Item 1",
        _game.Provider.GetUIDebugStructureString()
      );
    }

    /// <summary>
    /// The number of observers watching a reactive property
    /// </summary>
    private static int ObserverCount<T>(ReactiveProperty<T> property)
      where T : struct
    {
      var field = typeof(ReactiveProperty<T>).GetField("_observers", BindingFlags.NonPublic | BindingFlags.Instance);
      return ((ICollection)field!.GetValue(property)!).Count;
    }
  }
}
