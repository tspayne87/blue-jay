using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Text;

namespace BlueJay.Common.Events.Touch
{
  /// <summary>
  /// Base touch event, one is dispatched for each finger on the screen every frame
  /// </summary>
  public class TouchEvent
  {
    /// <summary>
    /// The id of the finger, stays the same from the press until the release so fingers can be told apart
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The position of the finger on the screen
    /// </summary>
    public Vector2 Position { get; set; }

    /// <summary>
    /// The pressure of the touch, if the device reports it
    /// </summary>
    public float Pressure { get; set; }
  }
}
