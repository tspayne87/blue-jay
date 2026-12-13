using BlueJay.Component.System.Interfaces;
using BlueJay.UI.Addons;
using BlueJay.UI.Component.Test.Components;
using System;
using System.Linq;

namespace BlueJay.UI.Component.Test
{
  /// <summary>
  /// Templates are parsed once and shared, so what one use of a component changes must not show up in another use
  /// </summary>
  public class TemplateTest : ComponentTest
  {
    private const string Template = "<Container><StyledChildComponent Style=\"Width: 10\" /><StyledChildComponent /></Container>";

    /// <summary>
    /// The width and height of each child component's root, in order
    /// </summary>
    private (int? Width, int? Height)[] ChildSizes()
    {
      var root = _game.Provider.GetFirstUIRootEntity();
      Assert.NotNull(root);
      return root.GetAddon<LineageAddon>().Children
        .Select(x => x.GetAddon<StyleAddon>().Style)
        .Select(x => (x.Width, x.Height))
        .ToArray();
    }

    [Fact]
    public void AStyleOnOneUseOfAComponentStaysOnThatUse()
    {
      _game.Provider.ParseJayTML(Template, typeof(StyledHostComponent))!.GenerateUI();

      Assert.Equal(new (int?, int?)[] { (10, 5), (null, 5) }, ChildSizes());
    }

    [Fact]
    public void BuildingTheSameTemplateAgainGivesTheSameResult()
    {
      for (var i = 0; i < 3; ++i)
      {
        var previous = _game.Provider.GetFirstUIRootEntity();
        if (previous != null)
          _game.Provider.RemoveUIEntity(previous);
        _game.Provider.ParseJayTML(Template, typeof(StyledHostComponent))!.GenerateUI();

        Assert.Equal(new (int?, int?)[] { (10, 5), (null, 5) }, ChildSizes());
      }
    }
  }
}
