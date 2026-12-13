using BlueJay.UI.Component.Elements.Attributes;
using BlueJay.UI.Component.Nodes;

namespace BlueJay.UI.Component.Elements
{
  /// <summary>
  /// A comment that was added in the parsed string
  /// </summary>
  internal class UICommentElement : UIElement
  {
    /// <summary>
    /// Constructor of the comment element
    /// </summary>
    public UICommentElement()
      : base("comment", new List<UIElementAttribute>()) { }

    /// <inheritdoc />
    protected override Node? CreateNode(NodeScope scope)
      => null;
  }
}
