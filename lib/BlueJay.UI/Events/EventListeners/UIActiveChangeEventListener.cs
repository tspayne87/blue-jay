using BlueJay.Component.System.Events;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.UI.Layout;

namespace BlueJay.UI.Events.EventListeners
{
  /// <summary>
  /// Requests a layout of the element's tree when a UI entity is shown or hidden
  /// </summary>
  internal class UIActiveChangeEventListener : EventListener<ActiveChangeEvent>
  {
    /// <summary>
    /// The layout service to request a layout from
    /// </summary>
    private readonly UILayoutService _layout;

    /// <summary>
    /// Constructor to build out the listener
    /// </summary>
    /// <param name="layout">The layout service to request a layout from</param>
    public UIActiveChangeEventListener(UILayoutService layout)
    {
      _layout = layout;
    }

    /// <inheritdoc />
    public override bool ShouldProcess(IEvent<ActiveChangeEvent> evt)
      => evt.Target is IEntity entity && entity.Layer == UIStatic.LayerName;

    /// <inheritdoc />
    public override void Process(IEvent<ActiveChangeEvent> evt)
      => _layout.RequestLayout((IEntity)evt.Target!);
  }
}
