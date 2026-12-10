using BlueJay.Component.System.Interfaces;
using BlueJay.Common.Events.GamePad;
using BlueJay.Events.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace BlueJay.Common.Systems
{
  /// <summary>
  /// The gamepad system that is meant to trigger events out of the state of up to four gamepads
  /// </summary>
  /// <remarks>
  /// Button and trigger events fire when they change, stick events fire when a stick moves and
  /// <see cref="GamePadConnectionEvent"/> fires when a gamepad connects or disconnects. Events are only created
  /// when something listens for them, so the system does not allocate otherwise.
  /// </remarks>
  public class GamepadSystem : IUpdateSystem
  {
    /// <summary>
    /// The gamepads that are checked each frame
    /// </summary>
    private static readonly PlayerIndex[] _players = [PlayerIndex.One, PlayerIndex.Two, PlayerIndex.Three, PlayerIndex.Four];

    /// <summary>
    /// The state tracked for each gamepad, in the same order as <see cref="_players"/>
    /// </summary>
    private readonly GamePadHandler[] _handlers;

    /// <summary>
    /// Constructor is meant to initialize the gamepad system so we can start processing gamepad events
    /// </summary>
    /// <param name="queue">The event queue we will be dispatching events too</param>
    public GamepadSystem(IEventQueue queue)
    {
      _handlers = new GamePadHandler[_players.Length];
      for (var i = 0; i < _handlers.Length; ++i)
        _handlers[i] = new GamePadHandler(queue, _players[i]);
    }

    /// <inheritdoc />
    public void OnUpdate()
    {
      for (var i = 0; i < _handlers.Length; ++i)
      {
        var state = GetState(_players[i]);
        _handlers[i].Update(state);
      }
    }

    /// <summary>
    /// Reads the current state of a gamepad, override to supply input from somewhere other than the gamepads
    /// </summary>
    /// <param name="index">The gamepad to read</param>
    /// <returns>Will return the gamepad state for this frame</returns>
    protected virtual GamePadState GetState(PlayerIndex index) => GamePad.GetState(index);

    /// <summary>
    /// Tracks the previous state of one gamepad and sends events when it changes
    /// </summary>
    private class GamePadHandler
    {
      /// <summary>
      /// Every button, walked each frame
      /// </summary>
      private static readonly GamePadButtonEvent.ButtonType[] _buttons = EnumHelper.Values<GamePadButtonEvent.ButtonType>();

      /// <summary>
      /// Every trigger, walked each frame
      /// </summary>
      private static readonly GamePadTriggerEvent.TriggerType[] _triggerTypes = EnumHelper.Values<GamePadTriggerEvent.TriggerType>();

      /// <summary>
      /// Every stick, walked each frame
      /// </summary>
      private static readonly GamePadStickEvent.ThumbStickType[] _stickTypes = EnumHelper.Values<GamePadStickEvent.ThumbStickType>();

      /// <summary>
      /// Whether each button was down last frame
      /// </summary>
      private readonly bool[] _pressed = new bool[_buttons.Length];

      /// <summary>
      /// The value of each trigger last frame
      /// </summary>
      private readonly float[] _triggers = new float[_triggerTypes.Length];

      /// <summary>
      /// The value of each stick last frame
      /// </summary>
      private readonly Vector2[] _sticks = new Vector2[_stickTypes.Length];

      /// <summary>
      /// The current event queue that should process events
      /// </summary>
      private readonly IEventQueue _queue;

      /// <summary>
      /// The gamepad this handler tracks
      /// </summary>
      private readonly PlayerIndex _index;

      /// <summary>
      /// Constructor to build out the handler for one gamepad
      /// </summary>
      /// <param name="queue">The event queue we will be dispatching events too</param>
      /// <param name="index">The gamepad this handler tracks</param>
      public GamePadHandler(IEventQueue queue, PlayerIndex index)
      {
        _queue = queue;
        _index = index;
      }

      /// <summary>
      /// Whether the gamepad was connected last frame
      /// </summary>
      private bool _connected;

      /// <summary>
      /// Sends connection changes and the events for everything that changed since the last frame
      /// </summary>
      /// <param name="state">The gamepad state for this frame</param>
      public void Update(GamePadState state)
      {
        if (state.IsConnected)
        {
          if (!_connected)
            SendConnection(true);
          Handle(state);
        }
        else if (_connected)
        {
          // Let go of everything that was held before saying the gamepad is gone
          Handle(GamePadState.Default);
          SendConnection(false);
        }
      }

      /// <summary>
      /// Records the connection and tells listeners about it
      /// </summary>
      /// <param name="connected">Whether the gamepad is now connected</param>
      private void SendConnection(bool connected)
      {
        _connected = connected;
        if (_queue.HasListeners<GamePadConnectionEvent>())
          _queue.DispatchEvent(new GamePadConnectionEvent() { Index = _index, Connected = connected });
      }

      /// <summary>
      /// Sends the events for everything that changed since the last frame
      /// </summary>
      /// <param name="state">The gamepad state for this frame</param>
      private void Handle(GamePadState state)
      {
        HandleButtons(state);
        HandleTriggers(state);
        HandleSticks(state);
      }

      private void HandleButtons(GamePadState state)
      {
        var sendDown = _queue.HasListeners<GamePadButtonDownEvent>();
        var sendUp = _queue.HasListeners<GamePadButtonUpEvent>();
        for (var i = 0; i < _buttons.Length; ++i)
        {
          var down = GetButtonState(state, _buttons[i]) == ButtonState.Pressed;
          var wasDown = _pressed[i];
          _pressed[i] = down;

          if (down && !wasDown && sendDown)
            _queue.DispatchEvent(new GamePadButtonDownEvent() { Type = _buttons[i], Index = _index });
          else if (!down && wasDown && sendUp)
            _queue.DispatchEvent(new GamePadButtonUpEvent() { Type = _buttons[i], Index = _index });
        }
      }

      private void HandleTriggers(GamePadState state)
      {
        var send = _queue.HasListeners<GamePadTriggerEvent>();
        for (var i = 0; i < _triggerTypes.Length; ++i)
        {
          var value = GetTriggerState(state, _triggerTypes[i]);
          if (value != _triggers[i])
          {
            if (send)
              _queue.DispatchEvent(new GamePadTriggerEvent() { Value = value, PreviousValue = _triggers[i], Type = _triggerTypes[i], Index = _index });
            _triggers[i] = value;
          }
        }
      }

      private void HandleSticks(GamePadState state)
      {
        var send = _queue.HasListeners<GamePadStickEvent>();
        for (var i = 0; i < _stickTypes.Length; ++i)
        {
          var value = GetStickState(state, _stickTypes[i]);
          if (value != _sticks[i])
          {
            if (send)
              _queue.DispatchEvent(new GamePadStickEvent() { Value = value, PreviousValue = _sticks[i], Type = _stickTypes[i], Index = _index });
            _sticks[i] = value;
          }
        }
      }

      private static ButtonState GetButtonState(GamePadState state, GamePadButtonEvent.ButtonType type)
      {
        switch (type)
        {
          case GamePadButtonEvent.ButtonType.DPadDown: return state.DPad.Down;
          case GamePadButtonEvent.ButtonType.DPadLeft: return state.DPad.Left;
          case GamePadButtonEvent.ButtonType.DPadRight: return state.DPad.Right;
          case GamePadButtonEvent.ButtonType.DPadUp: return state.DPad.Up;
          case GamePadButtonEvent.ButtonType.RightShoulder: return state.Buttons.RightShoulder;
          case GamePadButtonEvent.ButtonType.LeftStick: return state.Buttons.LeftStick;
          case GamePadButtonEvent.ButtonType.LeftShoulder: return state.Buttons.LeftShoulder;
          case GamePadButtonEvent.ButtonType.Start: return state.Buttons.Start;
          case GamePadButtonEvent.ButtonType.Y: return state.Buttons.Y;
          case GamePadButtonEvent.ButtonType.X: return state.Buttons.X;
          case GamePadButtonEvent.ButtonType.RightStick: return state.Buttons.RightStick;
          case GamePadButtonEvent.ButtonType.Back: return state.Buttons.Back;
          case GamePadButtonEvent.ButtonType.A: return state.Buttons.A;
          case GamePadButtonEvent.ButtonType.B: return state.Buttons.B;
          case GamePadButtonEvent.ButtonType.BigButton: return state.Buttons.BigButton;
        }
        throw new ArgumentException("The enum type was not defined in the switch", nameof(type));
      }

      private static float GetTriggerState(GamePadState state, GamePadTriggerEvent.TriggerType type)
      {
        switch (type)
        {
          case GamePadTriggerEvent.TriggerType.Left: return state.Triggers.Left;
          case GamePadTriggerEvent.TriggerType.Right: return state.Triggers.Right;
        }
        throw new ArgumentException("The enum type was not defined in the switch", nameof(type));
      }

      private static Vector2 GetStickState(GamePadState state, GamePadStickEvent.ThumbStickType type)
      {
        switch (type)
        {
          case GamePadStickEvent.ThumbStickType.Left: return state.ThumbSticks.Left;
          case GamePadStickEvent.ThumbStickType.Right: return state.ThumbSticks.Right;
        }
        throw new ArgumentException("The enum type was not defined in the switch", nameof(type));
      }
    }
  }
}
