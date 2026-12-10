using System;
using BlueJay.Component.System.Interfaces;
using BlueJay.EventListeners;
using BlueJay.Events.Interfaces;
using BlueJay.Interfaces;
using BlueJay.Views;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay
{
  /// <summary>
  /// Helpers to add and remove systems through the service provider
  /// </summary>
  public static class ServiceProviderExtensions
  {
    /// <summary>
    /// Method is meant to add a system to the system collection and use DI to build out the object so that
    /// services and other DI components can be injected properly into the class
    /// </summary>
    /// <typeparam name="T">The current object we are adding to the service collection</typeparam>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <param name="parameters">The constructor parameters that do not exists in D</param>
    public static void AddSystem<T>(this IServiceProvider provider, params object[] parameters)
      where T : ISystem
    {
      var systems = provider.GetRequiredService<SystemTypeCollection>();
      if (!systems.Contains(typeof(T)))
      {
        var eventQueue = provider.GetRequiredService<IEventQueue>();
        var system = ActivatorUtilities.CreateInstance<T>(provider, parameters);

        // If this is an update system we need to add an event listener to the queue, keep the subscription so the
        // system can be removed later
        IDisposable? subscription = null;
        if (system is IUpdateSystem)
          subscription = eventQueue.AddEventListener(ActivatorUtilities.CreateInstance<UpdateEventListener>(provider, new object[] { system }));

        // If this is a draw system we need to add an event listener to the queue
        if (system is IDrawSystem)
          provider.GetRequiredService<DrawableSystemCollection>().Add(system);

        systems.Add(typeof(T), new SystemTypeCollection.Registration(system, subscription));
      }
    }

    /// <summary>
    /// Method is meant to remove a system that was added with <see cref="AddSystem{T}(IServiceProvider, object[])"/>,
    /// it stops updating and drawing and is disposed if it is disposable
    /// </summary>
    /// <typeparam name="T">The system type to remove</typeparam>
    /// <param name="provider">The service provider the system was added to</param>
    /// <returns>Will return true if the system had been added and was removed</returns>
    public static bool RemoveSystem<T>(this IServiceProvider provider)
      where T : ISystem
    {
      var systems = provider.GetRequiredService<SystemTypeCollection>();
      if (!systems.Remove(typeof(T), out var registration))
        return false;

      provider.GetRequiredService<DrawableSystemCollection>().Remove(registration.System);
      SystemTypeCollection.Release(registration);
      return true;
    }

    /// <summary>
    /// Method meant to include all the blue jay dependencies to the service collection
    /// </summary>
    /// <param name="collection">The collection we are adding dependencies too</param>
    /// <returns>Will return the collection for chaining</returns>
    public static IServiceCollection AddBlueJay(this IServiceCollection collection)
    {
      return collection
        .AddSingleton<IViewCollection, ViewCollection>()
        .AddScoped<DrawableSystemCollection>()
        // Tracks the systems added to each view's scope so they can be removed and disposed
        .AddScoped<SystemTypeCollection>();
    }

    /// <summary>
    /// Method is meant to add a view to the view collection and use DI to build out the object so that
    /// services and other DI components can be injected properly into the class
    /// </summary>
    /// <typeparam name="T">The current object we are adding to the view collection</typeparam>
    /// <param name="provider">The view provider we will use to find the collection and build out the object with</param>
    /// <returns>Will return the system that was created and added to the collection</returns>
    public static T SetStartView<T>(this IServiceProvider provider)
      where T : IView
    {
      return provider.GetRequiredService<IViewCollection>()
        .SetCurrent<T>();
    }
  }
}