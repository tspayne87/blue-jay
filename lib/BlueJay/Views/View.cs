using BlueJay.Events.Interfaces;
using BlueJay.Interfaces;
using BlueJay.Common.Systems;
using Microsoft.Extensions.DependencyInjection;
using System;
using BlueJay.EventListeners;
using BlueJay.Events.Lifecycle;
using BlueJay.Events;

namespace BlueJay.Views
{
  /// <summary>
  /// A basic view to render a collection of entities to the screen
  /// </summary>
  public abstract class View : IView
  {
    /// <summary>
    /// The scope we are currently working with
    /// </summary>
    private IServiceScope? _scope;

    /// <summary>
    /// The scope's event processor, resolved once so frames do not look it up
    /// </summary>
    private IEventProcessor? _processor;

    /// <summary>
    /// Getter to get the current service provider based on the scope
    /// </summary>
    protected IServiceProvider? ServiceProvider => _scope?.ServiceProvider;

    /// <summary>
    /// Initialization method is meant to set a new scope for the DI and have the view configure that provider once it has been created
    /// </summary>
    /// <param name="serviceProvider">The current service provider we are working with</param>
    public void Initialize(IServiceProvider serviceProvider)
    {
      // Lock to only allow the scope to be created once
      if (_scope != null) throw new InvalidOperationException("The view has already been initialized");

      _scope = serviceProvider.CreateScope();
      _processor = _scope.ServiceProvider.GetRequiredService<IEventProcessor>();
      ConfigureProvider(_scope.ServiceProvider);

      _scope.ServiceProvider.AddEventListener<DrawEventListener, DrawEvent>();
    }

    /// <summary>
    /// Abstract method is meant to add a hook once the provider has been created
    /// </summary>
    /// <param name="serviceProvider">The service provider that has been created from the collection</param>
    protected abstract void ConfigureProvider(IServiceProvider serviceProvider);

    /// <summary>
    /// The draw method is meant to draw data to the screen
    /// </summary>
    public virtual void Draw()
    {
      _processor?.Draw();
    }


    /// <summary>
    /// The update method is meant to update data to the screen
    /// </summary>
    public virtual void Update()
    {
      _processor?.Update();
    }

    /// <summary>
    /// Handle the activate event for the event queue
    /// </summary>
    public void Activate()
    {
      _processor?.Activate();
    }

    /// <summary>
    /// Handle the deactivate event for the event queue
    /// </summary>
    public void Deactivate()
    {
      _processor?.Deactivate();
    }

    /// <summary>
    /// Handle the exit event for the event queue
    /// </summary>
    public void Exit()
    {
      _processor?.Exit();
    }

    /// <summary>
    /// The enter method is meant to trigger when this view is set as the current
    /// </summary>
    public virtual void Enter() { }

    /// <summary>
    /// The leave method is meant to trigger when a new current view is set
    /// </summary>
    public virtual void Leave() { }

    /// <summary>
    /// Disposes the view's service scope, which disposes its systems, listeners and scoped services
    /// </summary>
    public void Dispose()
    {
      Dispose(true);
      GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Override to release resources owned by the view, call the base method to release the service scope
    /// </summary>
    /// <param name="disposing">True when called from <see cref="Dispose()"/></param>
    protected virtual void Dispose(bool disposing)
    {
      if (disposing)
      {
        _processor = null;
        _scope?.Dispose();
        _scope = null;
      }
    }
  }
}