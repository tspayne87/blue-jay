using BlueJay.Common.Events.Mouse;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.UI.Addons;
using BlueJay.UI.Layout;

namespace BlueJay.UI.Events.EventListeners
{
  /// <summary>
  /// Sends mouse moves to the UI (see <see cref="UIPointerRouter"/>) and tracks which elements the mouse is over: the
  /// element under the mouse and every one of its ancestors are hovered
  /// </summary>
  internal class UIMouseMoveEventListener : EventListener<MouseMoveEvent>
  {
    /// <summary>
    /// The event queue to dispatch with
    /// </summary>
    private readonly IEventQueue _eventQueue;

    /// <summary>
    /// The active UI entities
    /// </summary>
    private readonly IQuery _query;

    /// <summary>
    /// The layout service, used to lay out again when hover styles change
    /// </summary>
    private readonly UILayoutService _layout;

    /// <summary>
    /// The router that sends the move to the captured element or the one under the mouse
    /// </summary>
    private readonly UIPointerRouter _router;

    /// <summary>
    /// The elements hovered by the current move, reused between moves
    /// </summary>
    private readonly HashSet<IEntity> _hovered = new HashSet<IEntity>();

    /// <summary>
    /// Constructor to build out the listener
    /// </summary>
    /// <param name="eventQueue">The event queue to dispatch with</param>
    /// <param name="query">The query used to find the UI entities</param>
    /// <param name="layout">The layout service, used to lay out again when hover styles change</param>
    /// <param name="router">The router that sends the move to the captured element or the one under the mouse</param>
    public UIMouseMoveEventListener(IEventQueue eventQueue, IQuery query, UILayoutService layout, UIPointerRouter router)
    {
      _eventQueue = eventQueue;
      _query = query.WhereLayer(UIStatic.LayerName);
      _layout = layout;
      _router = router;
    }

    /// <inheritdoc />
    public override bool ShouldProcess(IEvent evt)
    {
      return evt.Target == null;
    }

    /// <inheritdoc />
    public override void Process(IEvent<MouseMoveEvent> evt)
    {
      // The move bubbles from the captured element when there is one, hover always follows the mouse
      var target = _router.Move(UIPointerRouter.MousePointerId, evt.Data.Position.ToVector2(), evt.Data);

      _hovered.Clear();
      for (var e = target; e != null; e = e.GetAddon<LineageAddon>().Parent)
        _hovered.Add(e);

      var changed = false;
      foreach (var entity in _query)
      {
        if (!entity.TryGetAddon<StyleAddon>(out var sa) || !sa.Hovering || _hovered.Contains(entity))
          continue;

        _eventQueue.DispatchEventNow(new MouseLeaveEvent() { Button = evt.Data.Button, Position = evt.Data.Position }, entity);
        sa.Hovering = false;
        entity.Update(sa);
        changed = true;
      }

      if (target != null)
      {
        for (var e = target; e != null; e = e.GetAddon<LineageAddon>().Parent)
        {
          _eventQueue.DispatchEventNow(new HoverEvent(evt.Data.Position), e);

          var sa = e.GetAddon<StyleAddon>();
          if (!sa.Hovering)
          {
            _eventQueue.DispatchEventNow(new MouseEnterEvent() { Button = evt.Data.Button, Position = evt.Data.Position }, e);
            sa.Hovering = true;
            e.Update(sa);
            changed = true;
          }
        }
      }

      // Hover styles can change sizes, colors and backgrounds, so lay out again (layout only redraws what changed)
      if (changed)
        _layout.RequestLayout();
    }
  }
}
