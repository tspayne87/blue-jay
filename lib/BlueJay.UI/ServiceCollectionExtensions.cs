using BlueJay.UI.Events;
using BlueJay.UI.Factories;
using BlueJay.UI.Layout;
using BlueJay.UI.Rendering;
using BlueJay.UI.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BlueJay.UI
{
  /// <summary>
  /// Service collections to add in various DI elements to the service collection
  /// </summary>
  public static class ServiceCollectionExtensions
  {
    /// <summary>
    /// Helper method is meant to add extra UI elements to DI
    /// </summary>
    /// <remarks>
    /// Everything is added with TryAdd, so it is safe to call more than once and a texture renderer registered before
    /// this call is kept
    /// </remarks>
    /// <param name="serviceCollection">The service collection we are wanting to add some items to</param>
    /// <returns>Will return the service collection given with the added items</returns>
    public static IServiceCollection AddUI(this IServiceCollection serviceCollection)
    {
      serviceCollection.TryAddSingleton<IUITextureRenderer, GraphicsUITextureRenderer>();
      // Scoped so every view lays out its own UI
      serviceCollection.TryAddScoped<UILayoutService>();
      serviceCollection.TryAddScoped<UIPointerRouter>();
      serviceCollection.TryAddScoped<IUIEntityFactory, UIEntityFactory>();
      serviceCollection.TryAddSingleton<UIService>();
      return serviceCollection;
    }
  }
}
