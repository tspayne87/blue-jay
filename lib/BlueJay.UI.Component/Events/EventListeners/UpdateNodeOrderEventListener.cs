using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.UI.Component.Nodes;

namespace BlueJay.UI.Component.Events.EventListeners
{
  /// <summary>
  /// Puts the lineage children of the elements that changed this frame in template order
  /// </summary>
  internal class UpdateNodeOrderEventListener : EventListener<UpdateNodeOrder>
  {
    /// <summary>
    /// Keeps the elements whose children changed
    /// </summary>
    private readonly NodeOrderService _order;

    /// <summary>
    /// Constructor to build out the listener
    /// </summary>
    /// <param name="order">Keeps the elements whose children changed</param>
    public UpdateNodeOrderEventListener(NodeOrderService order)
    {
      _order = order;
    }

    /// <inheritdoc />
    public override void Process(IEvent<UpdateNodeOrder> evt)
      => _order.Flush();
  }
}
