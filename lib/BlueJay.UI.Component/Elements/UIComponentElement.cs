using BlueJay.UI.Component.Elements.Attributes;
using BlueJay.UI.Component.Language;
using BlueJay.UI.Component.Nodes;

namespace BlueJay.UI.Component.Elements
{
  /// <summary>
  /// The representation of the component element
  /// </summary>
  internal class UIComponentElement : UIElement
  {
    /// <summary>
    /// The type of component we will need to create when generating the node
    /// </summary>
    protected readonly Type _type;

    /// <summary>
    /// The template cache the component's own template comes from
    /// </summary>
    private readonly JayTMLTemplateCache _templates;

    /// <summary>
    /// Constructo meant to create a component element to unwrap on creation
    /// </summary>
    /// <param name="type">The type of component that will need to be generated</param>
    /// <param name="attributes">The attributes that should be attached to the component being created</param>
    /// <param name="templates">The template cache the component's own template comes from</param>
    public UIComponentElement(Type type, List<UIElementAttribute> attributes, JayTMLTemplateCache templates)
      : base(type.Name, attributes)
    {
      _type = type;
      _templates = templates;
    }

    /// <inheritdoc />
    protected override Node? CreateNode(NodeScope scope)
    {
      // The component's template is parsed once, each use of it builds its own nodes in its own scope
      var root = _templates.Get(_type)?.GenerateShadowTree(scope.AddChild(_type));
      if (root == null)
        return null;

      InjectAttributes(root);
      return root;
    }

    /// <inheritdoc />
    protected override Node? GetSlottedNode(Node? node)
    {
      if (node != null)
      {
        var slot = FindSlot(node);
        if (slot != null)
          return slot;
      }
      return null;
    }

    /// <summary>
    /// Helper method meant to find the slot node from the generated node
    /// </summary>
    /// <param name="node">The node we need to check children on to find the slot node</param>
    /// <returns>Will return the first slot node found</returns>
    private SlotNode? FindSlot(Node node)
    {
      foreach (var child in node.Children)
      {
        if (child is SlotNode slot)
          return slot;

        var found = FindSlot(child);
        if (found != null)
          return found;
      }
      return null;
    }

    /// <summary>
    /// Helper method meant to inject the attributes on this element into the base node that was created
    /// </summary>
    /// <param name="node"></param>
    private void InjectAttributes(Node node)
    {
      /// If for some reason this is not a NodeRoot we want to return and not attach anything
      if (node.Children.Count != 1 || !(node is NodeRoot))
        return;

      /// Iterate over all the current attributes to add them to the found node
      foreach (var attr in Attributes)
      {
        if (attr is ForAttribute || attr is IfAttribute || attr is ExpressionAttribute || attr is StringAttribute)
        {
          node.Attributes.Add(attr);
          continue;
        }

        attr.UseParentScope = true;
        var attributes = node.Children[0].Attributes;
        if (attr is StyleAttribute styleAttr)
        {
          // The node's style attribute comes from the shared template, so the merged one replaces it on this node only
          var index = attributes.FindIndex(x => x is StyleAttribute);
          if (index != -1)
          {
            attributes[index] = ((StyleAttribute)attributes[index]).Concat(styleAttr);
            continue;
          }
        }
        attributes.Add(attr);
      }
    }
  }
}