using BlueJay.UI.Component.Elements.Attributes;
using BlueJay.UI.Component.Nodes;

namespace BlueJay.UI.Component.Elements
{
  /// <summary>
  /// The basic container node that will create a container ui entity
  /// </summary>
  internal class UIContainerElement : UIElement
  {
    /// <summary>
    /// Constructor meant to build out a basic container element
    /// </summary>
    /// <param name="name">The name of the container element being created</param>
    /// <param name="attributes">The attributes that should be assigned for this container</param>
    public UIContainerElement(string name, List<UIElementAttribute> attributes)
      : base(name, attributes) { }

    /// <inheritdoc />
    protected override Node? CreateNode(NodeScope scope)
    {
      if (Name.Equals("Texture", StringComparison.OrdinalIgnoreCase))
        return new TextureNode(scope, Attributes);
      if (Name.Equals("Sprite", StringComparison.OrdinalIgnoreCase))
        return new SpriteNode(scope, Attributes);
      return new ContainerNode(scope, Attributes);
    }
  }
}
