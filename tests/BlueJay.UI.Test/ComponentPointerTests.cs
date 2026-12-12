using BlueJay.Common.Addons;
using BlueJay.Common.Events.Mouse;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events;
using BlueJay.UI.Addons;
using BlueJay.UI.Component;
using BlueJay.UI.Component.Attributes;
using BlueJay.UI.Component.Interactivity;
using BlueJay.UI.Component.Interactivity.Dropdown;
using BlueJay.UI.Component.Reactivity;
using BlueJay.UI.Events.EventListeners;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Holds the built-in input components the pointer tests click on
  /// </summary>
  [Component(typeof(SwitchInput), typeof(SliderInput), typeof(DropdownInput), typeof(DropdownMenu), typeof(DropdownItem))]
  public class PointerTestComponent : UIComponent
  {
    public readonly ReactiveProperty<bool> On = new ReactiveProperty<bool>(false);
    public readonly ReactiveProperty<int> Value = new ReactiveProperty<int>(0);
    public readonly ReactiveProperty<int> Max = new ReactiveProperty<int>(10);
    public readonly ReactiveProperty<int> Ticks = new ReactiveProperty<int>(10);
    public readonly NullableReactiveProperty<int> Selected = new NullableReactiveProperty<int>(null);
    public readonly ReactiveProperty<int> ItemValue = new ReactiveProperty<int>(3);
  }

  /// <summary>
  /// Tests that the built-in input components work with bubbling and pointer capture
  /// </summary>
  public class ComponentPointerTests : UITestBase
  {
    public ComponentPointerTests()
    {
      Provider.AddEventListener<UIMouseDownEventListener, MouseDownEvent>();
      Provider.AddEventListener<UIMouseMoveEventListener, MouseMoveEvent>();
      Provider.AddEventListener<UIMouseUpEventListener, MouseUpEvent>();
    }

    private PointerTestComponent Generate(string xml)
    {
      var node = Provider.ParseJayTML(xml, typeof(PointerTestComponent));
      Assert.NotNull(node);
      node.GenerateUI(TextStyle());
      Layout();
      return Assert.IsType<PointerTestComponent>(node.RootComponent);
    }

    private void Click(Vector2 at) => Click(at, at);

    private void Click(Vector2 down, Vector2 up, params Vector2[] moves)
    {
      Events.DispatchEvent(new MouseDownEvent() { Position = down.ToPoint() });
      Tick(2);
      foreach (var move in moves)
      {
        Events.DispatchEvent(new MouseMoveEvent() { Position = move.ToPoint() });
        Tick(2);
      }
      Events.DispatchEvent(new MouseUpEvent() { Position = up.ToPoint() });
      Tick(3);
    }

    /// <summary>
    /// The UI entities in tree order
    /// </summary>
    private IEnumerable<IEntity> Walk()
    {
      var root = Provider.GetFirstUIRootEntity();
      if (root == null) yield break;
      var stack = new Stack<IEntity>(new[] { root });
      while (stack.Count > 0)
      {
        var e = stack.Pop();
        yield return e;
        foreach (var child in e.GetAddon<LineageAddon>().Children.AsEnumerable().Reverse())
          stack.Push(child);
      }
    }

    private static Vector2 Inside(IEntity e) => e.GetAddon<PositionAddon>().Position + new Vector2(2, 2);

    [Fact]
    public void ClickingTheSwitchThumbTogglesOnce()
    {
      var component = Generate("<Container Style=\"Width: 40\"><SwitchInput Style=\"Height: 20\" :Model=\"On\" /></Container>");
      var thumb = Walk().Last();

      Click(Inside(thumb));

      Assert.True(component.On.Value);
    }

    [Fact]
    public void DraggingTheSliderPastItsEndKeepsMovingIt()
    {
      var component = Generate("<Container Style=\"Width: 200\"><SliderInput :Model=\"Value\" :Max=\"Max\" :Ticks=\"Ticks\" /></Container>");
      var thumb = Walk().Last();
      var start = Inside(thumb);

      // The pointer ends far outside the slider, capture keeps the drag going
      Click(start, new Vector2(900, 900), new Vector2(100, start.Y), new Vector2(900, 900));

      Assert.Equal(10, component.Value.Value);
    }

    [Fact]
    public void MovingOverTheSliderWithoutPressingDoesNothing()
    {
      var component = Generate("<Container Style=\"Width: 200\"><SliderInput :Model=\"Value\" :Max=\"Max\" :Ticks=\"Ticks\" /></Container>");
      var thumb = Walk().Last();

      Events.DispatchEvent(new MouseMoveEvent() { Position = (Inside(thumb) + new Vector2(100, 0)).ToPoint() });
      Tick(3);

      Assert.Equal(0, component.Value.Value);
    }

    /// <summary>
    /// A dropdown built the way the sample page builds one, the menu component shows and hides the items
    /// </summary>
    private const string Dropdown = "<DropdownInput :Model=\"Selected\"><DropdownMenu><DropdownItem :Value=\"ItemValue\" /></DropdownMenu></DropdownInput>";

    [Fact]
    public void TheDropdownMenuOpensAndClosesFromTheHeader()
    {
      var component = Generate(Dropdown);
      var dropdown = Provider.GetFirstUIRootEntity()!;
      Assert.DoesNotContain("Test: 3", Provider.GetUIDebugStructureString());

      Click(Inside(dropdown));
      Assert.Contains("Test: 3", Provider.GetUIDebugStructureString());

      Click(Inside(dropdown));
      Assert.DoesNotContain("Test: 3", Provider.GetUIDebugStructureString());
    }

    [Fact]
    public void ClickingADropdownItemSelectsItAndClosesTheMenu()
    {
      var component = Generate(Dropdown);
      var dropdown = Provider.GetFirstUIRootEntity()!;
      var menu = Assert.Single(component.Children.OfType<DropdownInput>());
      Click(Inside(dropdown));
      Tick(2);

      // The item is the deepest container that is not text
      var item = Walk().Last(x => !x.Contains<TextAddon>());
      Click(Inside(item));

      Assert.Equal(3, component.Selected.Value);
      Assert.False(menu.ShowMenu.Value);
      Assert.DoesNotContain("Test: 3", Provider.GetUIDebugStructureString());
    }
  }
}
