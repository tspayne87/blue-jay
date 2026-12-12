using BlueJay.Common.Events.Touch;
using BlueJay.Events;
using BlueJay.Events.Interfaces;

namespace BlueJay.UI.Events.EventListeners
{
  /// <summary>
  /// Sends a touch to the UI element under it, which captures the touch until it is released
  /// </summary>
  internal class UITouchDownEventListener : EventListener<TouchDownEvent>
  {
    /// <summary>
    /// The router that sends pointer input to UI elements
    /// </summary>
    private readonly UIPointerRouter _router;

    /// <summary>
    /// Constructor to build out the listener
    /// </summary>
    /// <param name="router">The router that sends pointer input to UI elements</param>
    public UITouchDownEventListener(UIPointerRouter router)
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
    public override void Process(IEvent<TouchDownEvent> evt)
    {
      // A touch on the UI is not passed on to the game underneath it
      if (_router.Down(evt.Data.Id, evt.Data.Position, evt.Data))
        evt.StopPropagation();
    }
  }
}
