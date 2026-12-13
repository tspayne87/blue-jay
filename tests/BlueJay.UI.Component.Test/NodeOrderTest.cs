using BlueJay.Component.System.Interfaces;
using BlueJay.UI.Addons;
using BlueJay.UI.Component.Test.Components;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Generic;
using System.Linq;

namespace BlueJay.UI.Component.Test
{
  /// <summary>
  /// New elements join the end of their parent's lineage children, the once a frame order pass puts them back in template
  /// order, for each changed parent
  /// </summary>
  public class NodeOrderTest : ComponentTest
  {
    private const string LoopThenEnd = "<Container><Container for=\"#item in {{Items}}\">Row {{#item}}</Container><Container>End</Container></Container>";

    private CollectionComponent Build(string template)
    {
      // Views register this, it keeps the elements in template order
      _game.Provider.AddUIComponentSystems();
      var node = _game.Provider.ParseJayTML(template, typeof(CollectionComponent));
      node!.GenerateUI();
      _game.NextTick();
      return (CollectionComponent)node.RootComponent!;
    }

    /// <summary>
    /// The text of each child of a root, in the order layout places them
    /// </summary>
    private static string[] Texts(IEntity root)
      => root.GetAddon<LineageAddon>().Children.Select(x => x.GetAddon<LineageAddon>().Children[0].GetAddon<TextAddon>().Text).ToArray();

    private List<IEntity> Roots()
      => _game.Provider.GetRequiredService<BlueJay.Component.System.Interfaces.IQuery<LineageAddon>>()
        .WhereLayer(UIStatic.LayerName).Where(x => x.GetAddon<LineageAddon>().Parent == null).ToList();

    [Fact]
    public void ARowAddedToALoopStaysBeforeTheElementsAfterTheLoop()
    {
      var component = Build(LoopThenEnd);
      var root = Roots().Single();
      Assert.Equal(new[] { "Row 1", "Row 2", "Row 3", "End" }, Texts(root));

      component.Items.Add(4);
      _game.NextTick();

      Assert.Equal(new[] { "Row 1", "Row 2", "Row 3", "Row 4", "End" }, Texts(root));
    }

    [Fact]
    public void AnElementShownByAnIfTakesItsPlaceInTheTemplate()
    {
      _game.Provider.AddUIComponentSystems();
      var node = _game.Provider.ParseJayTML("<Container><Container if=\"Count > 0\">Shown</Container><Container>End</Container></Container>", typeof(BaseComponent))!;
      node.GenerateUI();
      _game.NextTick();
      var component = (BaseComponent)node.RootComponent!;
      var root = Roots().Single();
      Assert.Equal(new[] { "End" }, Texts(root));

      component.Count.Value = 1;
      _game.NextTick();

      Assert.Equal(new[] { "Shown", "End" }, Texts(root));
    }

    [Fact]
    public void EveryTreeChangedInOneFrameIsPutInOrder()
    {
      // The order pass used to be queued once per frame for the first changed tree only
      var first = Build(LoopThenEnd);
      var node = _game.Provider.ParseJayTML(LoopThenEnd, typeof(CollectionComponent))!;
      node.GenerateUI();
      var second = (CollectionComponent)node.RootComponent!;
      _game.NextTick();

      first.Items.Add(4);
      second.Items.Add(5);
      _game.NextTick();

      var roots = Roots();
      Assert.Equal(2, roots.Count);
      Assert.Contains(roots, x => Texts(x).SequenceEqual(new[] { "Row 1", "Row 2", "Row 3", "Row 4", "End" }));
      Assert.Contains(roots, x => Texts(x).SequenceEqual(new[] { "Row 1", "Row 2", "Row 3", "Row 5", "End" }));
    }
  }
}
