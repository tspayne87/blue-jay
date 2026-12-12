using BlueJay.Common.Events.Touch;
using BlueJay.Events;
using BlueJay.Events.Interfaces;

namespace BlueJay.UI.Events.EventListeners
{
  /// <summary>
  /// Sends a touch move to the UI element that captured the touch, or else the one under it
  /// </summary>
  internal class UITouchMoveEventListener : EventListener<TouchMoveEvent>
  {
    /// <summary>
    /// The router that sends pointer input to UI elements
    /// </summary>
    private readonly UIPointerRouter _router;

    /// <summary>
    /// Constructor to build out the listener
    /// </summary>
    /// <param name="router">The router that sends pointer input to UI elements</param>
    public UITouchMoveEventListener(UIPointerRouter router)
    {
      _router = router;
    }

    /// <inheritdoc />
    public override bool ShouldProcess(IEvent evt)
    {
      // Only the original input, the copies sent to elements have a target
      return evt.Target == null && base.ShouldProcess(evt);
    }

    /// <inheritdoc />
    public override void Process(IEvent<TouchMoveEvent> evt)
    {
      if (_router.Move(evt.Data.Id, evt.Data.Position, evt.Data) != null)
        evt.StopPropagation();
    }
  }
}
