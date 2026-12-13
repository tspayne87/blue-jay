using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.UI.Layout;

namespace BlueJay.UI.Events.EventListeners
{
  /// <summary>
  /// Turns a UIUpdateEvent into a layout request, so any number of them in a frame cause a single layout
  /// </summary>
  internal class UILayoutRequestEventListener : EventListener<UIUpdateEvent>
  {
    /// <summary>
    /// The layout service of this scope
    /// </summary>
    private readonly UILayoutService _layout;

    /// <summary>
    /// Constructor to build out the listener
    /// </summary>
    /// <param name="layout">The layout service of this scope</param>
    public UILayoutRequestEventListener(UILayoutService layout)
    {
      _layout = layout;
    }

    /// <inheritdoc />
    public override void Process(IEvent<UIUpdateEvent> evt)
    {
      if (evt.Data.Element == null)
        _layout.RequestLayout(evt.Data.Size);
      else
        _layout.RequestLayout(evt.Data.Size, evt.Data.Element);
    }
  }
}
