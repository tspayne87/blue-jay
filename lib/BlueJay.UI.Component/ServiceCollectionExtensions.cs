using BlueJay.UI.Component.Language;
using BlueJay.UI.Component.Nodes;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.UI.Component
{
  /// <summary>
  /// Set of methods that are meant to add in items to the service collection
  /// </summary>
  public static class ServiceCollectionExtensions
  {
    /// <summary>
    /// Helper method is meant to add extra UI elements to DI
    /// </summary>
    /// <remarks>
    /// Also adds the UI services through <see cref="BlueJay.UI.ServiceCollectionExtensions.AddUI"/>
    /// </remarks>
    /// <param name="serviceCollection">The service collection we are wanting to add some items to</param>
    /// <returns>Will return the service collection given with the added items</returns>
    public static IServiceCollection AddComponentUI(this IServiceCollection serviceCollection)
    {
      return serviceCollection
        // Nodes create their elements through the UI services
        .AddUI()
        // Templates do not depend on the view, so each one is parsed once for the whole game
        .AddSingleton<JayTMLTemplateCache>()
        .AddScoped<UIComponentCollection>()
        .AddScoped<UIComponentFactory>()
        .AddScoped<NodeOrderService>()
        .AddScoped<NodeServices>();
    }
  }
}
