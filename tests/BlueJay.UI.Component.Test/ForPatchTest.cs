using BlueJay.Component.System.Interfaces;
using BlueJay.UI.Addons;
using BlueJay.UI.Component.Test.Components;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BlueJay.UI.Component.Test
{
  /// <summary>
  /// A loop over a reactive collection only touches the item that changed, and keeps every other item's elements
  /// </summary>
  public class ForPatchTest : ComponentTest
  {
    private CollectionComponent Build()
    {
      // Views register this, it keeps the elements in template order
      _game.Provider.AddUIComponentSystems();
      var node = _game.Provider.ParseJayTML("<Container><Container for=\"#item in {{Items}}\">Row {{#item}}</Container></Container>", typeof(CollectionComponent));
      node!.GenerateUI();
      _game.NextTick(); // Lets the element order settle
      return (CollectionComponent)node.RootComponent!;
    }

    /// <summary>
    /// The row containers in the order the UI holds them
    /// </summary>
    private List<IEntity> Rows()
    {
      _game.NextTick();
      return _game.Provider.GetFirstUIRootEntity()!.GetAddon<LineageAddon>().Children.ToList();
    }

    /// <summary>
    /// The text of each row in the order the UI holds them
    /// </summary>
    private string[] Texts()
      => Rows().Select(x => x.GetAddon<LineageAddon>().Children[0].GetAddon<TextAddon>().Text).ToArray();

    [Fact]
    public void AddingAnItemBuildsOnlyThatItem()
    {
      var component = Build();
      var before = Rows();

      component.Items.Add(4);

      var after = Rows();
      Assert.Equal(new[] { "Row 1", "Row 2", "Row 3", "Row 4" }, Texts());
      Assert.Equal(before, after.Take(3));
    }

    [Fact]
    public void InsertingAnItemPutsItInPlace()
    {
      var component = Build();
      var before = Rows();

      component.Items.Insert(1, 9);
      component.Items.Insert(0, 8);

      var after = Rows();
      Assert.Equal(new[] { "Row 8", "Row 1", "Row 9", "Row 2", "Row 3" }, Texts());
      Assert.Same(before[0], after[1]);
      Assert.Same(before[1], after[3]);
      Assert.Same(before[2], after[4]);
    }

    [Fact]
    public void RemovingAnItemRemovesOnlyThatItem()
    {
      var component = Build();
      var before = Rows();

      component.Items.RemoveAt(1);
      Assert.Equal(new[] { "Row 1", "Row 3" }, Texts());

      component.Items.Remove(1);
      Assert.Equal(new[] { "Row 3" }, Texts());
      Assert.Same(before[2], Rows()[0]);
    }

    [Fact]
    public void ReplacingAnItemRebuildsOnlyThatItem()
    {
      var component = Build();
      var before = Rows();

      component.Items[1] = 7;

      var after = Rows();
      Assert.Equal(new[] { "Row 1", "Row 7", "Row 3" }, Texts());
      Assert.Same(before[0], after[0]);
      Assert.NotSame(before[1], after[1]);
      Assert.Same(before[2], after[2]);
    }

    [Fact]
    public void ClearingAndReplacingTheListRebuildsIt()
    {
      var component = Build();

      component.Items.Clear();
      Assert.Empty(Rows());

      component.Items.Value = new List<int>() { 5, 6 };
      Assert.Equal(new[] { "Row 5", "Row 6" }, Texts());

      component.Items.Add(7);
      Assert.Equal(new[] { "Row 5", "Row 6", "Row 7" }, Texts());
    }
  }
}
