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
    /// The layout service, used to lay out or repaint again when hover styles change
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
    /// The elements hovered after the last move: the element that was under the mouse and its ancestors. Only these can
    /// need a mouse leave, so a move costs the depth of the tree instead of the number of UI entities
    /// </summary>
    private List<IEntity> _chain = new List<IEntity>();

    /// <summary>
    /// The chain being built by the current move, swapped with <see cref="_chain"/> when the move is done
    /// </summary>
    private List<IEntity> _nextChain = new List<IEntity>();

    /// <summary>
    /// Elements whose hover changed their colors only, repainted once the move is done
    /// </summary>
    private readonly List<IEntity> _repaint = new List<IEntity>();

    /// <summary>
    /// Elements whose hover change needs a layout, each asks for a layout of its own tree. Reused between moves
    /// </summary>
    private readonly List<IEntity> _relayout = new List<IEntity>();

    /// <summary>
    /// Constructor to build out the listener
    /// </summary>
    /// <param name="eventQueue">The event queue to dispatch with</param>
    /// <param name="layout">The layout service, used to lay out or repaint again when hover styles change</param>
    /// <param name="router">The router that sends the move to the captured element or the one under the mouse</param>
    public UIMouseMoveEventListener(IEventQueue eventQueue, UILayoutService layout, UIPointerRouter router)
    {
      _eventQueue = eventQueue;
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
      _nextChain.Clear();
      for (var e = target; e != null; e = e.GetAddon<LineageAddon>().Parent)
      {
        _hovered.Add(e);
        _nextChain.Add(e);
      }

      // Elements the mouse left, innermost first. Elements hidden or removed since the last move are let go of too
      _repaint.Clear();
      _relayout.Clear();
      foreach (var entity in _chain)
      {
        if (_hovered.Contains(entity) || !entity.TryGetAddon<StyleAddon>(out var sa) || !sa.Hovering)
          continue;

        _eventQueue.DispatchEventNow(new MouseLeaveEvent() { Button = evt.Data.Button, Position = evt.Data.Position }, entity);
        sa.Hovering = false;
        entity.Update(sa);
        HoverChanged(entity, sa);
      }

      foreach (var e in _nextChain)
      {
        _eventQueue.DispatchEventNow(new HoverEvent(evt.Data.Position), e);

        var sa = e.GetAddon<StyleAddon>();
        if (!sa.Hovering)
        {
          _eventQueue.DispatchEventNow(new MouseEnterEvent() { Button = evt.Data.Button, Position = evt.Data.Position }, e);
          sa.Hovering = true;
          e.Update(sa);
          HoverChanged(e, sa);
        }
      }
      (_chain, _nextChain) = (_nextChain, _chain);

      // Hover styles that change sizes, fonts, nine patches or the like need a layout. Ones that only change colors are
      // repainted: background colors are read when drawing, text colors are passed down to the text. Elements without a
      // hover style look the same either way and need neither
      foreach (var entity in _relayout)
        _layout.RequestLayout(entity);
      foreach (var entity in _repaint)
        _layout.Repaint(entity);
    }

    /// <summary>
    /// Works out what a hover change on an element needs: a layout of its tree, or a repaint when only colors change
    /// </summary>
    /// <param name="entity">The element whose hover changed</param>
    /// <param name="sa">Its style addon, already showing the new hover state</param>
    private void HoverChanged(IEntity entity, StyleAddon sa)
    {
      if (sa.HoverStyle == null)
        return;
      if (UILayoutService.ChangesLayout(sa.Style, sa.HoverStyle))
        _relayout.Add(entity);
      else
        _repaint.Add(entity);
    }
  }
}
