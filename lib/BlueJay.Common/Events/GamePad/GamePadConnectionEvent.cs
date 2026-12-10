using Microsoft.Xna.Framework;

namespace BlueJay.Common.Events.GamePad
{
  /// <summary>
  /// Sent when a gamepad is connected or disconnected
  /// </summary>
  /// <remarks>
  /// When a gamepad disconnects, up events are sent first for anything that was held so nothing stays pressed.
  /// </remarks>
  public sealed class GamePadConnectionEvent
  {
    /// <summary>
    /// The gamepad that changed
    /// </summary>
    public PlayerIndex Index { get; set; }

    /// <summary>
    /// True when the gamepad was connected, false when it was disconnected
    /// </summary>
    public bool Connected { get; set; }
  }
}
