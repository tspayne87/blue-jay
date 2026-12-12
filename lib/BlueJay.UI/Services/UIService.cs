using BlueJay.Component.System.Interfaces;

namespace BlueJay.UI.Services
{
  /// <summary>
  /// Global service for UI to track various things based on interactions
  /// </summary>
  public class UIService
  {
    /// <summary>
    /// The currently focused entity on the UI
    /// </summary>
    public IEntity? FocusedEntity { get; set; }

    /// <summary>
    /// The element that has captured the pointer, it gets the pointer's moves and release until the pointer is released
    /// </summary>
    /// <remarks>
    /// Pressing an element captures the pointer for it, so drags keep working after the pointer leaves the element
    /// </remarks>
    public IEntity? PointerCapture { get; private set; }

    /// <summary>
    /// Sends the pointer's moves and release to this element until the pointer is released, wherever the pointer goes
    /// </summary>
    /// <remarks>
    /// Pressing an element already captures the pointer for it, call this from a press handler to hand capture to another
    /// element, such as a slider's track instead of its thumb
    /// </remarks>
    /// <param name="entity">The element that should get the pointer</param>
    public void CapturePointer(IEntity entity)
    {
      PointerCapture = entity;
    }

    /// <summary>
    /// Releases the pointer, its moves and release go back to the element under it
    /// </summary>
    public void ReleasePointerCapture()
    {
      PointerCapture = null;
    }
  }
}
