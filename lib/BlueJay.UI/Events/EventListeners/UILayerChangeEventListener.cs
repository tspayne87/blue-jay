using BlueJay.Component.System.Events;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.UI.Addons;
using BlueJay.UI.Layout;

namespace BlueJay.UI.Events.EventListeners
{
  /// <summary>
  /// Requests a layout when an entity joins or leaves the UI layer
  /// </summary>
  internal class UILayerChangeEventListener : EventListener<LayerChangeEvent>
  {
    /// <summary>
    /// The layout service to request a layout from
    /// </summary>
    private readonly UILayoutService _layout;

    /// <summary>
    /// Constructor to build out the listener
    /// </summary>
    /// <param name="layout">The layout service to request a layout from</param>
    public UILayerChangeEventListener(UILayoutService layout)
    {
      _layout = layout;
    }

    /// <inheritdoc />
    public override bool ShouldProcess(IEvent<LayerChangeEvent> evt)
      => evt.Data.Previous == UIStatic.LayerName || evt.Data.Current == UIStatic.LayerName;

    /// <inheritdoc />
    public override void Process(IEvent<LayerChangeEvent> evt)
    {
      if (evt.Data.Current != UIStatic.LayerName && evt.Target is IEntity entity)
      {
        // A removed entity must not be drawn or hit by the layout that is still current
        _layout.Forget(entity);

        // Nor be sent a mouse leave later: entities keep their addons after they are removed
        if (entity.TryGetAddon<StyleAddon>(out var sa) && sa.Hovering)
        {
          sa.Hovering = false;
          entity.Update(sa);
        }
      }
      else if (evt.Target is IEntity added && added.Contains<LineageAddon>())
        _layout.RequestLayout(added);

      // An element made by the UI factories joins the layer before it is linked to its parent, so the factory asks for
      // the layout of its tree once it is linked
    }
  }
}
