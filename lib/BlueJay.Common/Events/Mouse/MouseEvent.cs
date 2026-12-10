using Microsoft.Xna.Framework;

namespace BlueJay.Common.Events.Mouse
{
  /// <summary>
  /// Basic mouse event
  /// </summary>
  public abstract class MouseEvent
  {
    /// <summary>
    /// The current position of the mouse relative to the screen
    /// </summary>
    public Point Position { get; set; }

    /// <summary>
    /// The current button being pressed if null no button is being pressed
    /// </summary>
    public ButtonType? Button { get; set; }

    /// <summary>
    /// The different type of button types that could exist
    /// </summary>
    public enum ButtonType
    {
      /// <summary>
      /// The right mouse button
      /// </summary>
      Right,

      /// <summary>
      /// The middle mouse button, usually the scroll wheel
      /// </summary>
      Middle,

      /// <summary>
      /// The left mouse button
      /// </summary>
      Left,

      /// <summary>
      /// The first extra mouse button, usually back
      /// </summary>
      XButton1,

      /// <summary>
      /// The second extra mouse button, usually forward
      /// </summary>
      XButton2
    }
  }
}
