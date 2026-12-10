using BlueJay.Core.Interfaces;
using BlueJay.Core;
using BlueJay.Core.Containers;
using BlueJay.Utils;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using BlueJay.Events;
using BlueJay.Component.System;
using BlueJay.Events.Interfaces;
using BlueJay.EventListeners;
using BlueJay.Events.Lifecycle;

namespace BlueJay.Moq
{
  /// <summary>
  /// Helper class is meant to mimic what the component game system does and
  /// adds in logic to progress frame by frame to make sure data is processed properly
  /// </summary>
  /// <remarks>
  /// Registers the same core services a real game does, with mocks standing in for MonoGame. Systems added through
  /// <c>AddSystem</c> are updated and drawn by <see cref="NextTick()"/>, which also advances <see cref="IDeltaService"/>.
  /// </remarks>
  public class MockComponentSystemGame : IDisposable
  {
    /// <summary>
    /// The frame length used by <see cref="NextTick()"/>, one frame at 60 frames per second
    /// </summary>
    public static readonly TimeSpan DefaultFrameTime = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    /// <summary>
    /// The current service scope
    /// </summary>
    private IServiceScope _scope;

    /// <summary>
    /// The service provider meant to allow for dependency injection
    /// </summary>
    private ServiceProvider _root;

    /// <summary>
    /// The delta service that <see cref="NextTick(TimeSpan)"/> advances
    /// </summary>
    private readonly DeltaService _delta = new DeltaService();

    /// <summary>
    /// The current provider for dependency injection
    /// </summary>
    public IServiceProvider Provider { get => _scope.ServiceProvider; }

    /// <summary>
    /// The content manager, register assets on it so systems can load them
    /// </summary>
    public MockContentManagerContainer Content { get; } = new MockContentManagerContainer();

    /// <summary>
    /// The sprite batch mock, use it to verify what systems drew
    /// </summary>
    public Mock<ISpriteBatchContainer> SpriteBatch { get; } = new Mock<ISpriteBatchContainer>();

    /// <summary>
    /// The graphics device mock
    /// </summary>
    public Mock<IGraphicsDeviceContainer> GraphicsDevice { get; } = new Mock<IGraphicsDeviceContainer>();

    /// <summary>
    /// Constructor is meant to include various mocks and get the game setup and ready for testing
    /// the codebase
    /// </summary>
    public MockComponentSystemGame()
    {
      var serviceCollection = new ServiceCollection()
        .AddSingleton<IContentManagerContainer>(Content)
        .AddSingleton(MockScreen())
        .AddSingleton<IDeltaService>(_delta)
        .AddSingleton(SpriteBatch.Object)
        .AddSingleton(GraphicsDevice.Object)
        .AddBlueJayEvents()
        .AddBlueJaySystem()
        .AddBlueJay();

      _root = serviceCollection.BuildServiceProvider();
      _scope = _root.CreateScope();

      // A real view registers the draw listener on its scope, do the same so draw systems run
      Provider.AddEventListener<DrawEventListener, DrawEvent>();
    }

    /// <summary>
    /// Trigger the next tick to occur, or the next frame in the game, using <see cref="DefaultFrameTime"/>
    /// </summary>
    public void NextTick() => NextTick(DefaultFrameTime);

    /// <summary>
    /// Trigger the next tick to occur: advances the delta by the elapsed time, then updates and draws
    /// </summary>
    /// <param name="elapsed">The time that passed since the last frame</param>
    public void NextTick(TimeSpan elapsed)
    {
      _delta.Advance(elapsed);
      var processor = Provider.GetRequiredService<IEventProcessor>();
      processor.Update();
      processor.Draw();
    }

    /// <summary>
    /// Dispose method meant to clear resources when this object is destoryed
    /// </summary>
    public void Dispose()
    {
      _scope.Dispose();
      _root.Dispose();
    }

    /// <summary>
    /// Helper method is meant to mock a screen to use from when doing various calculations
    /// </summary>
    /// <returns>Will return the mocked screen viewport</returns>
    private IScreenViewport MockScreen()
    {
      var screen = new Mock<IScreenViewport>();
      screen.Setup(x => x.Width).Returns(100);
      screen.Setup(x => x.Height).Returns(100);

      return screen.Object;
    }
  }
}
