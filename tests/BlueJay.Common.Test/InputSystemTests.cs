using BlueJay.Common.Events.GamePad;
using BlueJay.Common.Events.Keyboard;
using BlueJay.Common.Events.Mouse;
using BlueJay.Common.Systems;
using BlueJay.Events.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace BlueJay.Common.Test
{
  public class InputSystemTests : SystemTestBase
  {
    private class ScriptedKeyboard : KeyboardSystem
    {
      public KeyboardState Next;
      public ScriptedKeyboard(IEventQueue queue) : base(queue) { }
      protected override KeyboardState GetState() => Next;
    }

    private class ScriptedMouse : MouseSystem
    {
      public MouseState Next;
      public bool Active = true;
      public ScriptedMouse(IEventQueue queue) : base(queue) { }
      protected override MouseState GetState() => Next;
      protected override bool IsActive() => Active;
    }

    private class ScriptedGamepad : GamepadSystem
    {
      public GamePadState One;
      public ScriptedGamepad(IEventQueue queue) : base(queue) { }
      protected override GamePadState GetState(PlayerIndex index) => index == PlayerIndex.One ? One : GamePadState.Default;
    }

    private readonly List<string> _events = new List<string>();
    private IEventQueue Queue => Provider.GetRequiredService<IEventQueue>();

    private void Listen<T>(Func<T, string> describe)
      => Queue.AddEventListener<T>(x => { _events.Add(describe(x)); return true; });

    private static MouseState Mouse(int x, int y, int scroll = 0, bool left = false)
      => new MouseState(x, y, scroll, left ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);

    private static GamePadState Pad(Vector2 leftStick, bool a = false)
      => new GamePadState(new GamePadThumbSticks(leftStick, Vector2.Zero), new GamePadTriggers(0, 0),
        new GamePadButtons(a ? Buttons.A : 0), new GamePadDPad());

    [Fact]
    public void KeyboardSendsDownPressHeldPressAndUp()
    {
      var keyboard = new ScriptedKeyboard(Queue);
      Listen<KeyboardDownEvent>(x => $"down {x.Key}");
      Listen<KeyboardPressEvent>(x => $"press {x.Key}");
      Listen<KeyboardUpEvent>(x => $"up {x.Key}");

      keyboard.Next = new KeyboardState(Keys.A);
      keyboard.OnUpdate(); Game.NextTick();
      keyboard.OnUpdate(); Game.NextTick();
      keyboard.Next = new KeyboardState();
      keyboard.OnUpdate(); Game.NextTick();

      Assert.Equal(new[] { "down A", "press A", "press A", "up A" }, _events);
    }

    [Fact]
    public void KeyboardTracksKeysEvenWithoutListeners()
    {
      var keyboard = new ScriptedKeyboard(Queue);

      // Pressed while nothing listened, so adding an up listener later still sees the release
      keyboard.Next = new KeyboardState(Keys.B);
      keyboard.OnUpdate(); Game.NextTick();
      Listen<KeyboardUpEvent>(x => $"up {x.Key}");
      keyboard.Next = new KeyboardState();
      keyboard.OnUpdate(); Game.NextTick();

      Assert.Equal(new[] { "up B" }, _events);
    }

    [Fact]
    public void MouseSendsButtonMoveAndScroll()
    {
      var mouse = new ScriptedMouse(Queue);
      Listen<MouseDownEvent>(x => $"down {x.Button}");
      Listen<MouseUpEvent>(x => $"up {x.Button}");
      Listen<MouseMoveEvent>(x => $"move {x.Position.X},{x.Position.Y}");
      Listen<ScrollEvent>(x => $"scroll {x.ScrollWheelValue}");

      mouse.Next = Mouse(0, 0);
      mouse.OnUpdate(); Game.NextTick();
      mouse.Next = Mouse(5, 5, left: true);
      mouse.OnUpdate(); Game.NextTick();
      mouse.Next = Mouse(5, 5, scroll: 120);
      mouse.OnUpdate(); Game.NextTick();

      Assert.Equal(new[] { "down Left", "move 5,5", "up Left", "scroll 120" }, _events);
    }

    [Fact]
    public void GamepadSendsButtonsAndOnlyChangedSticks()
    {
      var gamepad = new ScriptedGamepad(Queue);
      Listen<GamePadButtonDownEvent>(x => $"down {x.Type} {x.Index}");
      Listen<GamePadButtonUpEvent>(x => $"up {x.Type} {x.Index}");
      Listen<GamePadStickEvent>(x => $"stick {x.Type} {x.Value.X}");

      gamepad.One = Pad(Vector2.Zero, a: true);
      gamepad.OnUpdate(); Game.NextTick();
      gamepad.One = Pad(new Vector2(0.5f, 0), a: true);
      gamepad.OnUpdate(); Game.NextTick();
      gamepad.OnUpdate(); Game.NextTick(); // Nothing changed
      gamepad.One = Pad(new Vector2(0.5f, 0));
      gamepad.OnUpdate(); Game.NextTick();

      Assert.Equal(new[] { "down A One", "stick Left 0.5", "up A One" }, _events);
    }

    [Fact]
    public void InputSystemsDoNotAllocateWithoutListeners()
    {
      var keyboard = new ScriptedKeyboard(Queue) { Next = new KeyboardState(Keys.A, Keys.LeftShift) };
      var mouse = new ScriptedMouse(Queue);
      var gamepad = new ScriptedGamepad(Queue) { One = Pad(Vector2.Zero, a: true) };

      // Warm up so first call JIT work is not counted
      keyboard.OnUpdate(); mouse.OnUpdate(); gamepad.OnUpdate();

      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var i = 0; i < 50; ++i)
      {
        mouse.Next = Mouse(i, i, scroll: i, left: i % 2 == 0);
        gamepad.One = Pad(new Vector2(i % 2, 0), a: i % 2 == 0);
        keyboard.OnUpdate();
        mouse.OnUpdate();
        gamepad.OnUpdate();
      }
      Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void MouseFirstFrameIsNotAMove()
    {
      var mouse = new ScriptedMouse(Queue);
      Listen<MouseMoveEvent>(x => $"move {x.Position.X},{x.Position.Y}");
      Listen<MouseDownEvent>(x => $"down {x.Button}");

      mouse.Next = Mouse(300, 200, left: true);
      mouse.OnUpdate(); Game.NextTick();
      mouse.OnUpdate(); Game.NextTick();

      Assert.Empty(_events);
    }

    [Fact]
    public void MouseIsIgnoredWhileTheWindowIsNotFocused()
    {
      var mouse = new ScriptedMouse(Queue);
      Listen<MouseMoveEvent>(x => $"move {x.Position.X},{x.Position.Y}");
      Listen<MouseDownEvent>(x => $"down {x.Button}");
      Listen<MouseUpEvent>(x => $"up {x.Button}");

      mouse.Next = Mouse(0, 0);
      mouse.OnUpdate(); Game.NextTick();

      mouse.Active = false;
      mouse.Next = Mouse(50, 50, left: true);
      mouse.OnUpdate(); Game.NextTick();

      // Back in focus with the button still held: no down for the click made elsewhere, the release is seen
      mouse.Active = true;
      mouse.Next = Mouse(50, 50);
      mouse.OnUpdate(); Game.NextTick();

      Assert.Equal(new[] { "up Left" }, _events);
    }

    [Fact]
    public void GamepadSendsConnectionChangesAndReleasesHeldButtons()
    {
      var gamepad = new ScriptedGamepad(Queue);
      Listen<GamePadConnectionEvent>(x => $"{(x.Connected ? "connected" : "disconnected")} {x.Index}");
      Listen<GamePadButtonDownEvent>(x => $"down {x.Type}");
      Listen<GamePadButtonUpEvent>(x => $"up {x.Type}");

      gamepad.One = Pad(Vector2.Zero, a: true);
      gamepad.OnUpdate(); Game.NextTick();
      gamepad.One = GamePadState.Default;
      gamepad.OnUpdate(); Game.NextTick();
      gamepad.OnUpdate(); Game.NextTick();

      Assert.Equal(new[] { "connected One", "down A", "up A", "disconnected One" }, _events);
    }
  }
}
