using BlueJay.Component.System.Collections;
using BlueJay.Component.System.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Component.System
{
  /// <summary>
  /// Registers the entity component system services
  /// </summary>
  public static class ServiceCollectionExtensions
  {
    /// <summary>
    /// Add BlueJay services used to process the internals of the component system
    /// </summary>
    /// <param name="collection">The service collection to configure scoped and singletons</param>
    /// <returns>Will return the collection for chaining</returns>
    public static IServiceCollection AddBlueJaySystem(this IServiceCollection collection)
    {

      return collection
        // Add Singletons for the project
        .AddSingleton<IFontCollection, FontCollection>()

        // Add Scoped 
        .AddScoped<ILayers, Layers>()
        .AddScoped<IEntityCollection, EntityCollection>()

        // Add Transient
        .AddTransient<IQuery, AllQuery>()
        .AddTransient(typeof(IQuery<>), typeof(Query<>))
        .AddTransient(typeof(IQuery<,>), typeof(Query<,>))
        .AddTransient(typeof(IQuery<,,>), typeof(Query<,,>))
        .AddTransient(typeof(IQuery<,,,>), typeof(Query<,,,>))
        .AddTransient(typeof(IQuery<,,,,>), typeof(Query<,,,,>))
        .AddTransient(typeof(IQuery<,,,,,>), typeof(Query<,,,,,>))
        .AddTransient(typeof(IQuery<,,,,,,>), typeof(Query<,,,,,,>))
        .AddTransient(typeof(IQuery<,,,,,,,>), typeof(Query<,,,,,,,>))
        .AddTransient(typeof(IQuery<,,,,,,,,>), typeof(Query<,,,,,,,,>))
        .AddTransient(typeof(IQuery<,,,,,,,,,>), typeof(Query<,,,,,,,,,>));
    }
  }
}
