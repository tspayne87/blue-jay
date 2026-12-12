using BlueJay.Common.Events.Touch;
using BlueJay.Events;
using BlueJay.Events.Interfaces;

namespace BlueJay.UI.Events.EventListeners
{
  /// <summary>
  /// Sends a touch release to the UI, ending capture and clicking, focusing or blurring elements like a mouse click
  /// </summary>
  internal class UITouchUpEventListener : EventListener<TouchUpEvent>
  {
    /// <summary>
    /// The router that sends pointer input to UI elements
    /// </summary>
    private readonly UIPointerRouter _router;

    /// <summary>
    /// Constructor to build out the listener
    /// </summary>
    /// <param name="router">The router that sends pointer input to UI elements</param>
    public UITouchUpEventListener(UIPointerRouter router)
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
    public override void Process(IEvent<TouchUpEvent> evt)
    {
      if (_router.Up(evt.Data.Id, evt.Data.Position, evt.Data))
        evt.StopPropagation();
    }
  }
}
