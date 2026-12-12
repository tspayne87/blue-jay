using BlueJay.Common.Events.Mouse;
using BlueJay.Common.Events.Touch;
using BlueJay.Events;
using BlueJay.UI.Events;
using BlueJay.UI.Events.EventListeners;
using BlueJay.UI.Factories;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Tests for how pointer input reaches UI elements
  /// </summary>
  public class InputTests : UITestBase
  {
    [Fact]
    public void TappingTheSameElementTwiceFocusesItOnce()
    {
      Provider.AddEventListener<UITouchDownEventListener, TouchDownEvent>();
      Provider.AddEventListener<UITouchUpEventListener, TouchUpEvent>();
      var root = Provider.AddContainer(TextStyle());
      Provider.AddText("Hi", parent: root);
      Layout();

      var focus = 0;
      var blur = 0;
      Provider.AddEventListener<FocusEvent>(x => { focus++; return true; }, root);
      Provider.AddEventListener<BlurEvent>(x => { blur++; return true; }, root);

      // A tap is a touch down then up, focus follows the release like a mouse click
      for (var i = 0; i < 2; ++i)
      {
        Events.DispatchEvent(new TouchDownEvent() { Position = new Vector2(5, 5) });
        Tick(2);
        Events.DispatchEvent(new TouchUpEvent() { Position = new Vector2(5, 5) });
        Tick(2);
      }

      // The text is never the target, so the container gets focus once and is never blurred
      Assert.Equal(1, focus);
      Assert.Equal(0, blur);
    }

    [Fact]
    public void ClickingTheSameElementTwiceFocusesItOnce()
    {
      Provider.AddEventListener<UIMouseUpEventListener, MouseUpEvent>();
      var root = Provider.AddContainer(TextStyle());
      Provider.AddText("Hi", parent: root);
      Layout();

      var focus = 0;
      var blur = 0;
      Provider.AddEventListener<FocusEvent>(x => { focus++; return true; }, root);
      Provider.AddEventListener<BlurEvent>(x => { blur++; return true; }, root);

      Events.DispatchEvent(new MouseUpEvent() { Position = new Point(5, 5) });
      Tick(2);
      Events.DispatchEvent(new MouseUpEvent() { Position = new Point(5, 5) });
      Tick(2);

      Assert.Equal(1, focus);
      Assert.Equal(0, blur);
    }
  }
}
