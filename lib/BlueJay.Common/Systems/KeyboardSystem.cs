using BlueJay.Component.System.Interfaces;
using BlueJay.Events.Interfaces;
using BlueJay.Common.Events.Keyboard;
using Microsoft.Xna.Framework.Input;

namespace BlueJay.Common.Systems
{
  /// <summary>
  /// The keyboard system that is meant to trigger events out of the keyboard state
  /// </summary>
  /// <remarks>
  /// A key going down sends <see cref="KeyboardDownEvent"/> and <see cref="KeyboardPressEvent"/>, a key held down sends
  /// <see cref="KeyboardPressEvent"/> every frame and a key going up sends <see cref="KeyboardUpEvent"/>. Events are only
  /// created when something listens for them, so the system does not allocate otherwise.
  /// </remarks>
  public class KeyboardSystem : IUpdateSystem
  {
    /// <summary>
    /// Every key, walked each frame
    /// </summary>
    private static readonly Keys[] _keys = EnumHelper.Values<Keys>();

    /// <summary>
    /// The current event queue that should process events
    /// </summary>
    private readonly IEventQueue _queue;

    /// <summary>
    /// Whether each key in <see cref="_keys"/> was down last frame
    /// </summary>
    private readonly bool[] _pressed;

    /// <summary>
    /// Constructor is meant to initialize the keyboard system so we can start processing the keyboard events to the system
    /// </summary>
    /// <param name="queue">The event queue we will be dispatching events too</param>
    public KeyboardSystem(IEventQueue queue)
    {
      _queue = queue;
      _pressed = new bool[_keys.Length];
    }

    /// <inheritdoc />
    public void OnUpdate()
    {
      var state = GetState();
      var shift = state.IsKeyDown(Keys.LeftShift) || state.IsKeyDown(Keys.RightShift);
      var ctrl = state.IsKeyDown(Keys.LeftControl) || state.IsKeyDown(Keys.RightControl);
      var alt = state.IsKeyDown(Keys.LeftAlt) || state.IsKeyDown(Keys.RightAlt);

      var sendDown = _queue.HasListeners<KeyboardDownEvent>();
      var sendPress = _queue.HasListeners<KeyboardPressEvent>();
      var sendUp = _queue.HasListeners<KeyboardUpEvent>();

      for (var i = 0; i < _keys.Length; ++i)
      {
        var key = _keys[i];
        var down = state.IsKeyDown(key);
        var wasDown = _pressed[i];
        _pressed[i] = down;

        if (down && !wasDown)
        {
          if (sendDown)
            _queue.DispatchEvent(new KeyboardDownEvent() { Key = key, CapsLock = state.CapsLock, NumLock = state.NumLock, Shift = shift, Ctrl = ctrl, Alt = alt });
          if (sendPress)
            _queue.DispatchEvent(new KeyboardPressEvent() { Key = key, CapsLock = state.CapsLock, NumLock = state.NumLock, Shift = shift, Ctrl = ctrl, Alt = alt });
        }
        else if (!down && wasDown)
        {
          if (sendUp)
            _queue.DispatchEvent(new KeyboardUpEvent() { Key = key, CapsLock = state.CapsLock, NumLock = state.NumLock, Shift = shift, Ctrl = ctrl, Alt = alt });
        }
        else if (down && sendPress)
        {
          _queue.DispatchEvent(new KeyboardPressEvent() { Key = key, CapsLock = state.CapsLock, NumLock = state.NumLock, Shift = shift, Ctrl = ctrl, Alt = alt });
        }
      }
    }

    /// <summary>
    /// Reads the current keyboard state, override to supply keys from somewhere other than the keyboard
    /// </summary>
    /// <returns>Will return the keyboard state for this frame</returns>
    protected virtual KeyboardState GetState() => Keyboard.GetState();
  }
}
