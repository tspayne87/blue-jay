using BlueJay.Component.System.Interfaces;
using BlueJay.Events.Interfaces;
using BlueJay.UI.Addons;
using BlueJay.UI.Layout;
using BlueJay.UI.Services;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Events
{
  /// <summary>
  /// Routes pointer input (mouse and touch) to UI elements, the one path both share so they behave the same
  /// </summary>
  /// <remarks>
  /// <para>
  /// Pointer events bubble like the DOM: they go to the element under the pointer, then to each of its parents, until a
  /// listener stops propagation (an @Event handler in UI.Component returns false). Focus, blur, mouse enter and mouse
  /// leave do not bubble.
  /// </para>
  /// <para>
  /// Pressing an element captures the pointer for it (<see cref="UIService.PointerCapture"/>): until the pointer is
  /// released its moves and release go to that element and bubble from there, wherever the pointer is. Hover still
  /// follows the pointer.
  /// </para>
  /// <para>
  /// A click (<see cref="SelectEvent"/>) fires on release when the pointer is released on the pressed element or inside
  /// it, and bubbles from the pressed element. Focus moves to the clicked element, any other press or release blurs the
  /// focused element.
  /// </para>
  /// </remarks>
  internal class UIPointerRouter
  {
    /// <summary>
    /// The id the mouse uses as a pointer, touches use their own ids
    /// </summary>
    public const int MousePointerId = -1;

    /// <summary>
    /// The event queue the element events are dispatched through
    /// </summary>
    private readonly IEventQueue _queue;

    /// <summary>
    /// The UI service holding focus and pointer capture
    /// </summary>
    private readonly UIService _service;

    /// <summary>
    /// The layout service used for hit testing
    /// </summary>
    private readonly UILayoutService _layout;

    /// <summary>
    /// The pointer that pressed and holds the capture, so a second finger does not steal or release it
    /// </summary>
    private int? _capturePointer;

    /// <summary>
    /// Constructor to build out the router
    /// </summary>
    /// <param name="queue">The event queue the element events are dispatched through</param>
    /// <param name="service">The UI service holding focus and pointer capture</param>
    /// <param name="layout">The layout service used for hit testing</param>
    public UIPointerRouter(IEventQueue queue, UIService service, UILayoutService layout)
    {
      _queue = queue;
      _service = service;
      _layout = layout;
    }

    /// <summary>
    /// A pointer was pressed: the element under it captures the pointer and gets the press
    /// </summary>
    /// <typeparam name="T">The type of the original pointer event</typeparam>
    /// <param name="pointer">The pointer id, <see cref="MousePointerId"/> for the mouse</param>
    /// <param name="position">Where the pointer was pressed</param>
    /// <param name="evt">The original pointer event, sent to the element and bubbled</param>
    /// <returns>Will return true if the press landed on the UI</returns>
    public bool Down<T>(int pointer, Vector2 position, T evt)
    {
      var target = _layout.HitTest(position);
      if (target == null)
        return false;

      // Capture first, so a press handler can hand the capture to another element or release it
      _service.CapturePointer(target);
      _capturePointer = pointer;
      Bubble(evt, target);
      return true;
    }

    /// <summary>
    /// A pointer moved: the move goes to the element that captured it, or else the element under it
    /// </summary>
    /// <typeparam name="T">The type of the original pointer event</typeparam>
    /// <param name="pointer">The pointer id, <see cref="MousePointerId"/> for the mouse</param>
    /// <param name="position">Where the pointer is</param>
    /// <param name="evt">The original pointer event, sent to the element and bubbled</param>
    /// <returns>Will return the element under the pointer, which hover follows even while captured</returns>
    public IEntity? Move<T>(int pointer, Vector2 position, T evt)
    {
      var hit = _layout.HitTest(position);
      var target = Captured(pointer) ?? hit;
      if (target != null)
        Bubble(evt, target);
      return hit;
    }

    /// <summary>
    /// A pointer was released: the release goes to the captured element (or the one under it), the capture ends,
    /// and a click and focus follow if it was released on the pressed element
    /// </summary>
    /// <typeparam name="T">The type of the original pointer event</typeparam>
    /// <param name="pointer">The pointer id, <see cref="MousePointerId"/> for the mouse</param>
    /// <param name="position">Where the pointer was released</param>
    /// <param name="evt">The original pointer event, sent to the element and bubbled</param>
    /// <returns>Will return true if the release landed on the UI or ended a capture</returns>
    public bool Up<T>(int pointer, Vector2 position, T evt)
    {
      var hit = _layout.HitTest(position);
      var captured = Captured(pointer);
      if (captured != null)
      {
        _service.ReleasePointerCapture();
        _capturePointer = null;
      }

      // A click needs the release on the pressed element or inside it. Without a press (no down listener), the release
      // alone clicks the element under the pointer
      var clicked = hit != null && (captured == null || IsWithin(hit, captured)) ? captured ?? hit : null;

      if (_service.FocusedEntity != null && _service.FocusedEntity != clicked)
      {
        _queue.DispatchEventNow(new BlurEvent(), _service.FocusedEntity);
        _service.FocusedEntity = null;
      }

      var target = captured ?? hit;
      if (target != null)
        Bubble(evt, target);

      if (clicked != null)
      {
        var point = position.ToPoint();
        Bubble(new SelectEvent() { Position = point }, clicked);
        if (_service.FocusedEntity != clicked)
          _queue.DispatchEventNow(new FocusEvent() { Position = point }, clicked);
        _service.FocusedEntity = clicked;
      }

      return target != null;
    }

    /// <summary>
    /// Sends an event to an element, then to each of its parents, until a listener stops propagation
    /// </summary>
    /// <typeparam name="T">The type of event</typeparam>
    /// <param name="evt">The event to send</param>
    /// <param name="target">The element the event starts at</param>
    public void Bubble<T>(T evt, IEntity target)
    {
      for (IEntity? e = target; e != null; e = e.TryGetAddon<LineageAddon>(out var la) ? la.Parent : null)
      {
        if (!_queue.DispatchEventNow(evt, e))
          break;
      }
    }

    /// <summary>
    /// The element holding this pointer's capture, dropping a capture whose element was hidden or removed
    /// </summary>
    /// <param name="pointer">The pointer id</param>
    /// <returns>Will return the captured element, or null when this pointer has no capture</returns>
    private IEntity? Captured(int pointer)
    {
      var captured = _service.PointerCapture;
      if (captured == null)
        return null;

      if (!captured.Active)
      {
        _service.ReleasePointerCapture();
        _capturePointer = null;
        return null;
      }

      // A capture taken outside a press (CapturePointer from code) belongs to whichever pointer comes next
      return _capturePointer == null || _capturePointer == pointer ? captured : null;
    }

    /// <summary>
    /// Determines if an element is the given ancestor or inside it
    /// </summary>
    private static bool IsWithin(IEntity entity, IEntity ancestor)
    {
      for (IEntity? e = entity; e != null; e = e.TryGetAddon<LineageAddon>(out var la) ? la.Parent : null)
        if (e == ancestor)
          return true;
      return false;
    }
  }
}
