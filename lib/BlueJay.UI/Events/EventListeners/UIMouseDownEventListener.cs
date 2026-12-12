using BlueJay.Common.Events.Mouse;
using BlueJay.Events;
using BlueJay.Events.Interfaces;

namespace BlueJay.UI.Events.EventListeners
{
  /// <summary>
  /// Sends a mouse press to the UI element under it, which captures the mouse until it is released
  /// </summary>
  internal class UIMouseDownEventListener : EventListener<MouseDownEvent>
  {
    /// <summary>
    /// The router that sends pointer input to UI elements
    /// </summary>
    private readonly UIPointerRouter _router;

    /// <summary>
    /// Constructor to build out the listener
    /// </summary>
    /// <param name="router">The router that sends pointer input to UI elements</param>
    public UIMouseDownEventListener(UIPointerRouter router)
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
    public override void Process(IEvent<MouseDownEvent> evt)
    {
      _router.Down(UIPointerRouter.MousePointerId, evt.Data.Position.ToVector2(), evt.Data);
    }
  }
}
