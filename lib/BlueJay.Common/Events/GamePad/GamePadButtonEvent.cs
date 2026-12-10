using Microsoft.Xna.Framework;

namespace BlueJay.Common.Events.GamePad
{
  /// <summary>
  /// The basic game pad button event
  /// </summary>
  public abstract class GamePadButtonEvent
  {
    /// <summary>
    /// The type of button we are dealing with from the gamepad
    /// </summary>
    public ButtonType Type { get; set; }

    /// <summary>
    /// The player index we are working with
    /// </summary>
    public PlayerIndex Index { get; set; }

    /// <summary>
    /// The different button types we are working with on the gamepad
    /// </summary>
    public enum ButtonType
    {
      /// <summary>
      /// Down on the directional pad
      /// </summary>
      DPadDown,

      /// <summary>
      /// Left on the directional pad
      /// </summary>
      DPadLeft,

      /// <summary>
      /// Right on the directional pad
      /// </summary>
      DPadRight,

      /// <summary>
      /// Up on the directional pad
      /// </summary>
      DPadUp,

      /// <summary>
      /// The right shoulder button
      /// </summary>
      RightShoulder,

      /// <summary>
      /// Pressing the left thumb stick in
      /// </summary>
      LeftStick,

      /// <summary>
      /// The left shoulder button
      /// </summary>
      LeftShoulder,

      /// <summary>
      /// The start button
      /// </summary>
      Start,

      /// <summary>
      /// The X face button
      /// </summary>
      X,

      /// <summary>
      /// The Y face button
      /// </summary>
      Y,

      /// <summary>
      /// Pressing the right thumb stick in
      /// </summary>
      RightStick,

      /// <summary>
      /// The back button
      /// </summary>
      Back,

      /// <summary>
      /// The A face button
      /// </summary>
      A,

      /// <summary>
      /// The B face button
      /// </summary>
      B,

      /// <summary>
      /// The big button, found on some Xbox controllers
      /// </summary>
      BigButton
    }
  }
}
