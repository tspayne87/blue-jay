using BlueJay.Component.System.Interfaces;
using BlueJay.Core;

namespace BlueJay.UI.Events
{
  /// <summary>
  /// UI Update event that is meant to determine the size of the screen
  /// </summary>
  public class UIUpdateEvent
  {
    /// <summary>
    /// The current size of the UI screen
    /// </summary>
    public Size Size { get; set; }

    /// <summary>
    /// The element that changed, if any. Only its tree is laid out again, unless the size changed too. Without an element
    /// every tree is laid out
    /// </summary>
    public IEntity? Element { get; set; }
  }
}
