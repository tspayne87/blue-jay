using BlueJay.Common.Events.Mouse;
using BlueJay.Events;
using BlueJay.Events.Interfaces;

namespace BlueJay.UI.Events.EventListeners
{
  /// <summary>
  /// Sends a mouse release to the UI, ending capture and clicking, focusing or blurring elements
  /// </summary>
  internal class UIMouseUpEventListener : EventListener<MouseUpEvent>
  {
    /// <summary>
    /// The router that sends pointer input to UI elements
    /// </summary>
    private readonly UIPointerRouter _router;

    /// <summary>
    /// Constructor to build out the listener
    /// </summary>
    /// <param name="router">The router that sends pointer input to UI elements</param>
    public UIMouseUpEventListener(UIPointerRouter router)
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
    public override void Process(IEvent<MouseUpEvent> evt)
    {
      _router.Up(UIPointerRouter.MousePointerId, evt.Data.Position.ToVector2(), evt.Data);
    }
  }
}
