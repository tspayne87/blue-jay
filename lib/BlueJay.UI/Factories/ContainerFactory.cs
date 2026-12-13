using BlueJay.Component.System.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.UI.Factories
{
  /// <summary>
  /// Factory to create containers that hold other UI elements
  /// </summary>
  public static class ContainerFactory
  {
    /// <summary>
    /// Method is meant to create a container for a collection of nodes
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <param name="style">The style of the container</param>
    /// <param name="hoverStyle">The style of the container while it is hovered</param>
    /// <param name="parent">The parent of the container</param>
    /// <returns>Will return the container entity</returns>
    public static IEntity AddContainer(this IServiceProvider provider, Style? style = null, ChildStyle? hoverStyle = null, IEntity? parent = null)
      => provider.GetRequiredService<IUIEntityFactory>().AddContainer(style, hoverStyle, parent);

    /// <summary>
    /// Method is meant to turn an entity that was already created into a container for a collection of nodes
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <param name="entity">The entity that should become the container</param>
    /// <param name="style">The style of the container</param>
    /// <param name="hoverStyle">The style of the container while it is hovered</param>
    /// <param name="parent">The parent of the container</param>
    /// <returns>Will return the container entity</returns>
    public static IEntity AddContainer(this IServiceProvider provider, IEntity entity, Style? style = null, ChildStyle? hoverStyle = null, IEntity? parent = null)
      => provider.GetRequiredService<IUIEntityFactory>().AddContainer(entity, style, hoverStyle, parent);
  }
}
