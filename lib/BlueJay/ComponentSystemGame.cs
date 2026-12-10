using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Extensions.DependencyInjection;
using System;
using BlueJay.Core;
using BlueJay.Core.Interfaces;
using BlueJay.Events.Interfaces;
using BlueJay.Events;
using BlueJay.Interfaces;
using BlueJay.Views;
using BlueJay.Component.System.Collections;
using BlueJay.Component.System;
using BlueJay.EventListeners;
using BlueJay.Events.Lifecycle;
using BlueJay.Utils;

namespace BlueJay
{
  /// <summary>
  /// Extension to the game object that builds out all the services and DI to get the component system working
  /// properly
  /// </summary>
  public abstract class ComponentSystemGame : Game
  {
    /// <summary>
    /// The current service collection we are using for DI
    /// </summary>
    private IServiceCollection _serviceCollection;

    /// <summary>
    /// The service provider for the DI implementation
    /// </summary>
    private IServiceProvider? _serviceProvider;

    /// <summary>
    /// The view collection, resolved once the provider is built so frames do not look it up
    /// </summary>
    private IViewCollection? _views;

    /// <summary>
    /// The delta service that can be injected by things in the system
    /// </summary>
    private DeltaService _deltaService;

    /// <summary>
    /// The graphics device manager
    /// </summary>
    protected GraphicsDeviceManager GraphicsManager { get; private set; }

    /// <summary>
    /// Constructore for the game to build out the graphice device manager as wellas start the service collection and delta
    /// services
    /// </summary>
    public ComponentSystemGame()
    {
      GraphicsManager = new GraphicsDeviceManager(this);
      _deltaService = new DeltaService();
      _serviceCollection = new ServiceCollection()
        .AddSingleton<IGraphicsDeviceService>(GraphicsManager)
        .AddSingleton<IDeltaService>(_deltaService);
    }

    /// <summary>
    /// Abstract method is meant to configure singletons into ehte service collection
    /// </summary>
    /// <param name="serviceCollection">The current service collection</param>
    protected abstract void ConfigureServices(IServiceCollection serviceCollection);

    /// <summary>
    /// Abstract method is meant to add a hook once the provider has been created
    /// </summary>
    /// <param name="serviceProvider">The service provider that has been created from the collection</param>
    protected abstract void ConfigureProvider(IServiceProvider serviceProvider);

    /// <summary>
    /// Lifecycle method is meant to add all meaningfull stuff into DI so it can be injected without knowing where it is
    /// </summary>
    protected override void LoadContent()
    {
      // All singletons that will never really change
      _serviceCollection.AddSingleton(this);
      _serviceCollection.AddSingleton<Game>(this); // So libraries without a reference to this project can check IsActive
      _serviceCollection.AddSingleton(Content);
      _serviceCollection.AddSingleton(Window);
      _serviceCollection.AddSingleton(GraphicsDevice);
      _serviceCollection.AddSingleton<SpriteBatch>();
      _serviceCollection.AddSingleton<IScreenViewport, ScreenViewport>();
      _serviceCollection.AddSingleton<IContentManagerContainer, ContentManagerContainer>();
      _serviceCollection.AddBlueJayEvents();
      _serviceCollection.AddBlueJaySystem();
      _serviceCollection.AddBlueJayCore();
      _serviceCollection.AddBlueJay();

      ConfigureServices(_serviceCollection);

      _serviceProvider = _serviceCollection.BuildServiceProvider();
      _views = _serviceProvider.GetRequiredService<IViewCollection>();
      ConfigureProvider(_serviceProvider);
    }

    /// <summary>
    /// Lifecycle method is meant to update the frame
    /// </summary>
    /// <param name="gameTime">The current elapsed game time</param>
    protected override void Update(GameTime gameTime)
    {
      _deltaService.Advance(gameTime.ElapsedGameTime);
      _views?.Current?.Update();

      base.Update(gameTime);
    }

    /// <summary>
    /// Lifecycle method is meant to draw items to the screen
    /// </summary>
    /// <param name="gameTime">The current elapsed game time</param>
    protected override void Draw(GameTime gameTime)
    {
      _views?.Current?.Draw();

      base.Draw(gameTime);
    }

    /// <inheritdoc />
    protected override void OnActivated(object sender, EventArgs args)
    {
      _views?.Current?.Activate();

      base.OnActivated(sender, args);
    }

    /// <inheritdoc />
    protected override void OnDeactivated(object sender, EventArgs args)
    {
      _views?.Current?.Deactivate();

      base.OnDeactivated(sender, args);
    }

    /// <summary>
    /// Disposes the service provider, which disposes the views, their systems and every service it created
    /// </summary>
    /// <param name="disposing">True when called from <see cref="Game.Dispose()"/></param>
    protected override void Dispose(bool disposing)
    {
      if (disposing)
      {
        _views = null;
        (_serviceProvider as IDisposable)?.Dispose();
        _serviceProvider = null;
      }

      base.Dispose(disposing);
    }

    /// <inheritdoc />
    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
      _views?.Current?.Exit();

      base.OnExiting(sender, args);
    }
  }
}
