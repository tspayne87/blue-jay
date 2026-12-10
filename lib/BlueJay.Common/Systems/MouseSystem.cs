using BlueJay.Common.Events.Mouse;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using static BlueJay.Common.Events.Mouse.MouseEvent;

namespace BlueJay.Common.Systems
{
  /// <summary>
  /// The mouse system that is meant to trigger events out of the mouse state
  /// </summary>
  /// <remarks>
  /// Events are only created when something listens for them, so the system does not allocate otherwise.
  /// </remarks>
  public class MouseSystem : IUpdateSystem
  {
    /// <summary>
    /// Every mouse button, walked each frame
    /// </summary>
    private static readonly ButtonType[] _buttons = EnumHelper.Values<ButtonType>();

    /// <summary>
    /// Whether each button in <see cref="_buttons"/> was down last frame
    /// </summary>
    private readonly bool[] _pressed;

    /// <summary>
    /// The current event queue that should process events
    /// </summary>
    private readonly IEventQueue _queue;

    /// <summary>
    /// The game, used to ignore the mouse while the window is not focused
    /// </summary>
    private readonly Game? _game;

    /// <summary>
    /// Whether a state has been read yet, the first one is only recorded so it does not look like the mouse moved
    /// </summary>
    private bool _hasState;

    /// <summary>
    /// The previous position of the mouse
    /// </summary>
    private Point PreviousPosition { get; set; }

    /// <summary>
    /// The previous scroll wheel value
    /// </summary>
    private int PreviousScrollWheelValue { get; set; }

    /// <summary>
    /// Constructor is meant to initialize the mouse system so we can start processing the mouse events to the system
    /// </summary>
    /// <param name="queue">The event queue we will be dispatching events too</param>
    /// <param name="game">The game, when given no events are sent while its window is not focused</param>
    public MouseSystem(IEventQueue queue, Game? game = null)
    {
      _queue = queue;
      _game = game;
      _pressed = new bool[_buttons.Length];

      PreviousPosition = Point.Zero;
      PreviousScrollWheelValue = 0;
    }

    /// <inheritdoc />
    public void OnUpdate()
    {
      // Get the current mouse state to process
      var state = GetState();

      // The first state and any state read while the window is not focused are only recorded, so nothing fires for
      // the cursor's starting position or for clicks made in other windows
      if (!_hasState || !IsActive())
      {
        _hasState = true;
        Record(state);
        return;
      }

      // Handle all the mouse up and down events based on the button pressed
      var sendDown = _queue.HasListeners<MouseDownEvent>();
      var sendUp = _queue.HasListeners<MouseUpEvent>();
      for (var i = 0; i < _buttons.Length; ++i)
      {
        var button = _buttons[i];
        var down = GetButtonState(state, button) == ButtonState.Pressed;
        var wasDown = _pressed[i];
        _pressed[i] = down;

        if (down && !wasDown && sendDown)
          _queue.DispatchEvent(new MouseDownEvent() { Position = state.Position, Button = button });
        else if (!down && wasDown && sendUp)
          _queue.DispatchEvent(new MouseUpEvent() { Position = state.Position, Button = button });
      }

      // Trigger event for when the mouse moves
      if (PreviousPosition != state.Position && _queue.HasListeners<MouseMoveEvent>())
      {
        ButtonType? key = null;
        if (state.LeftButton == ButtonState.Pressed) key = ButtonType.Left;
        else if (state.RightButton == ButtonState.Pressed) key = ButtonType.Right;
        else if (state.MiddleButton == ButtonState.Pressed) key = ButtonType.Middle;
        else if (state.XButton1 == ButtonState.Pressed) key = ButtonType.XButton1;
        else if (state.XButton2 == ButtonState.Pressed) key = ButtonType.XButton2;
        _queue.DispatchEvent(new MouseMoveEvent() { Position = state.Position, PreviousPosition = PreviousPosition, Button = key });
      }

      // Trigger event for scroll wheel
      if (PreviousScrollWheelValue != state.ScrollWheelValue && _queue.HasListeners<ScrollEvent>())
      {
        _queue.DispatchEvent(new ScrollEvent() { PreviousScrollWheelValue = PreviousScrollWheelValue, ScrollWheelValue = state.ScrollWheelValue, Position = state.Position });
      }

      Record(state);
    }

    /// <summary>
    /// Whether the game window is focused, override to decide focus some other way
    /// </summary>
    /// <returns>Will return true when input should be handled</returns>
    protected virtual bool IsActive() => _game?.IsActive ?? true;

    /// <summary>
    /// Remembers a state so the next frame can tell what changed
    /// </summary>
    /// <param name="state">The state to remember</param>
    private void Record(MouseState state)
    {
      for (var i = 0; i < _buttons.Length; ++i)
        _pressed[i] = GetButtonState(state, _buttons[i]) == ButtonState.Pressed;
      PreviousPosition = state.Position;
      PreviousScrollWheelValue = state.ScrollWheelValue;
    }

    /// <summary>
    /// Reads the current mouse state, override to supply input from somewhere other than the mouse
    /// </summary>
    /// <returns>Will return the mouse state for this frame</returns>
    protected virtual MouseState GetState() => Mouse.GetState();

    /// <summary>
    /// Helper method to get the state of a button
    /// </summary>
    /// <param name="state">The current mouse state</param>
    /// <param name="type">The button we are checking</param>
    /// <returns>Will return the state of the button</returns>
    private static ButtonState GetButtonState(MouseState state, ButtonType type)
    {
      switch (type)
      {
        case ButtonType.Left: return state.LeftButton;
        case ButtonType.Middle: return state.MiddleButton;
        case ButtonType.Right: return state.RightButton;
        case ButtonType.XButton1: return state.XButton1;
        case ButtonType.XButton2: return state.XButton2;
      }
      throw new ArgumentException("The enum type was not defined in the switch", nameof(type));
    }
  }
}
