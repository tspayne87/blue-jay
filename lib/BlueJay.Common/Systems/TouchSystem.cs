using System.Collections.Generic;
using Microsoft.Xna.Framework.Input.Touch;
using BlueJay.Common.Events.Touch;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events.Interfaces;
using BlueJay.Component.System;

namespace BlueJay.Common.Systems
{
  /// <summary>
  /// The touch system that is meant to trigger events out of the touch state
  /// </summary>
  public class TouchSystem : IUpdateSystem
  {
    /// <summary>
    /// The current event queue that should process events
    /// </summary>
    private readonly IEventQueue _queue;

    /// <inheritdoc />
    public AddonKey Key => AddonKey.None;

    /// <inheritdoc />
    public List<string> Layers => new List<string>();

    /// <summary>
    /// Constructor is meant to initialize the mouse system so we can start processing the mouse events to the system
    /// </summary>
    /// <param name="queue">The event queue we will be dispatching events too</param>
    public TouchSystem(IEventQueue queue)
    {
      _queue = queue;
    }

    /// <inheritdoc />
    public void OnUpdate()
    {
      // Report every finger, not just a lone one, so a second finger can not leave the first one stuck pressed
      foreach (var touch in GetState())
      {
        switch (touch.State)
        {
          case TouchLocationState.Pressed:
            _queue.DispatchEvent(new TouchDownEvent() { Id = touch.Id, Position = touch.Position, Pressure = touch.Pressure });
            break;
          case TouchLocationState.Released:
            _queue.DispatchEvent(new TouchUpEvent() { Id = touch.Id, Position = touch.Position, Pressure = touch.Pressure });
            break;
          case TouchLocationState.Moved:
            _queue.DispatchEvent(new TouchMoveEvent() { Id = touch.Id, Position = touch.Position, Pressure = touch.Pressure });
            break;
        }
      }
    }

    /// <summary>
    /// Reads the current touch state, override to supply touches from somewhere other than the touch panel
    /// </summary>
    /// <returns>Will return the touches for this frame</returns>
    protected virtual TouchCollection GetState() => TouchPanel.GetState();
  }
}
