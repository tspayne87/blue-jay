using BlueJay.Events.Interfaces;
using BlueJay.UI.Factories;
using BlueJay.Utils;

namespace BlueJay.UI.Component.Nodes
{
  /// <summary>
  /// The services the nodes of a view use, injected once per view and handed to the nodes through their scope since
  /// nodes are built per use from shared templates
  /// </summary>
  internal class NodeServices
  {
    /// <summary>
    /// Creates and removes the elements the nodes generate
    /// </summary>
    public IUIEntityFactory Entities { get; }

    /// <summary>
    /// The view's event queue, for element handlers and UI updates
    /// </summary>
    public IEventQueue Events { get; }

    /// <summary>
    /// The screen the UI is laid out on
    /// </summary>
    public IScreenViewport Screen { get; }

    /// <summary>
    /// Loads the textures of image elements
    /// </summary>
    public IContentManagerContainer Content { get; }

    /// <summary>
    /// Creates the components the nodes belong to
    /// </summary>
    public UIComponentFactory Components { get; }

    /// <summary>
    /// Keeps the lineage children of elements in template order
    /// </summary>
    public NodeOrderService Order { get; }

    /// <summary>
    /// Constructor meant to inject the services the nodes use
    /// </summary>
    /// <param name="entities">Creates and removes the elements the nodes generate</param>
    /// <param name="events">The view's event queue</param>
    /// <param name="screen">The screen the UI is laid out on</param>
    /// <param name="content">Loads the textures of image elements</param>
    /// <param name="components">Creates the components the nodes belong to</param>
    /// <param name="order">Keeps the lineage children of elements in template order</param>
    public NodeServices(IUIEntityFactory entities, IEventQueue events, IScreenViewport screen, IContentManagerContainer content, UIComponentFactory components, NodeOrderService order)
    {
      Order = order;
      Entities = entities;
      Events = events;
      Screen = screen;
      Content = content;
      Components = components;
    }
  }
}
