using BlueJay.Common.Events.Touch;
using BlueJay.Common.Systems;
using BlueJay.Events.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input.Touch;

namespace BlueJay.Common.Test
{
  public class TouchSystemTests : SystemTestBase
  {
    /// <summary>
    /// Touch system that reads scripted touch states instead of the real touch panel
    /// </summary>
    private class ScriptedTouchSystem : TouchSystem
    {
      public TouchCollection Next { get; set; } = new TouchCollection([]);

      public ScriptedTouchSystem(IEventQueue queue) : base(queue) { }

      protected override TouchCollection GetState() => Next;
    }

    private readonly ScriptedTouchSystem _system;
    private readonly List<string> _events = new List<string>();

    public TouchSystemTests()
    {
      // Driven by hand in Frame so the scripted state is set before each update
      var queue = Provider.GetRequiredService<IEventQueue>();
      _system = new ScriptedTouchSystem(queue);

      queue.AddEventListener<TouchDownEvent>(x => { _events.Add($"down {x.Id}"); return true; });
      queue.AddEventListener<TouchMoveEvent>(x => { _events.Add($"move {x.Id}"); return true; });
      queue.AddEventListener<TouchUpEvent>(x => { _events.Add($"up {x.Id}"); return true; });
    }

    private void Frame(params TouchLocation[] touches)
    {
      _system.Next = new TouchCollection(touches);
      _system.OnUpdate();
      Game.NextTick();
    }

    [Fact]
    public void EveryFingerIsReported()
    {
      Frame(new TouchLocation(1, TouchLocationState.Pressed, new Vector2(1, 1)),
            new TouchLocation(2, TouchLocationState.Pressed, new Vector2(5, 5)));
      Frame(new TouchLocation(1, TouchLocationState.Moved, new Vector2(2, 2)),
            new TouchLocation(2, TouchLocationState.Moved, new Vector2(6, 6)));

      Assert.Equal(new[] { "down 1", "down 2", "move 1", "move 2" }, _events);
    }

    [Fact]
    public void FirstFingerIsReleasedWhileASecondIsDown()
    {
      Frame(new TouchLocation(1, TouchLocationState.Pressed, Vector2.Zero));
      Frame(new TouchLocation(1, TouchLocationState.Moved, Vector2.Zero),
            new TouchLocation(2, TouchLocationState.Pressed, Vector2.One));
      Frame(new TouchLocation(1, TouchLocationState.Released, Vector2.Zero),
            new TouchLocation(2, TouchLocationState.Moved, Vector2.One));

      Assert.Equal(new[] { "down 1", "move 1", "down 2", "up 1", "move 2" }, _events);
    }

    [Fact]
    public void EventsCarryPosition()
    {
      TouchDownEvent? down = null;
      Provider.GetRequiredService<IEventQueue>().AddEventListener<TouchDownEvent>(x => { down = x; return true; });

      Frame(new TouchLocation(7, TouchLocationState.Pressed, new Vector2(3, 4)));

      Assert.NotNull(down);
      Assert.Equal(7, down!.Id);
      Assert.Equal(new Vector2(3, 4), down.Position);
    }
  }
}
