using BlueJay.UI.Component.Elements.Attributes;
using BlueJay.UI.Component.Nodes;

namespace BlueJay.UI.Component.Elements
{
  /// <summary>
  /// The slot element meant to create the slot node for where the node tree should continue on for
  /// a component element
  /// </summary>
  internal class UISlotElement : UIElement
  {
    /// <summary>
    /// The slot element constructo meant to attach the node scope and attributes for the scope itself
    /// </summary>
    /// <param name="attributes">The attributes for this slot</param>
    public UISlotElement(List<UIElementAttribute> attributes)
      : base("slot", attributes) { }

    /// <inheritdoc />
    protected override Node? CreateNode(NodeScope scope)
    {
      return new SlotNode(scope, Attributes);
    }
  }
}
