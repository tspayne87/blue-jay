using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.UI.Component.Nodes
{
  /// <summary>
  /// Creates components with their constructor services injected. The component type is only known when its template
  /// is used, so this is the one place UI.Component builds objects through the service provider
  /// </summary>
  internal class UIComponentFactory
  {
    /// <summary>
    /// The view's service provider, used only to construct components
    /// </summary>
    private readonly IServiceProvider _provider;

    /// <summary>
    /// Constructor meant to inject the provider components are built with
    /// </summary>
    /// <param name="provider">The view's service provider</param>
    public UIComponentFactory(IServiceProvider provider)
    {
      _provider = provider;
    }

    /// <summary>
    /// Creates a component of the given type
    /// </summary>
    /// <param name="type">The component type</param>
    /// <returns>Will return the new component</returns>
    /// <exception cref="ArgumentException">Thrown when the type is not a component</exception>
    public UIComponent Create(Type type)
      => ComponentTypeInfo.Of(type).Create(_provider, null) as UIComponent
        ?? throw new ArgumentException($"{type.Name} is not a UIComponent", nameof(type));
  }
}
