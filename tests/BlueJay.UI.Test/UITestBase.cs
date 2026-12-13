using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Events.Interfaces;
using BlueJay.Moq;
using BlueJay.UI.Component;
using BlueJay.UI.Events;
using BlueJay.UI.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Base for UI tests: a mock game with the UI services and layout listeners added, an 8x8 texture font named
  /// "Default" (every character is 8 pixels wide and 8 tall) and a fake renderer
  /// </summary>
  public abstract class UITestBase : IDisposable
  {
    /// <summary>
    /// The screen size layout runs against
    /// </summary>
    protected const int ScreenSize = 100;

    /// <summary>
    /// The mock game
    /// </summary>
    protected MockComponentSystemGame Game { get; }

    /// <summary>
    /// The fake renderer layout draws with
    /// </summary>
    internal FakeUITextureRenderer Renderer { get; } = new FakeUITextureRenderer();

    /// <summary>
    /// The scoped service provider of the game
    /// </summary>
    protected IServiceProvider Provider => Game.Provider;

    /// <summary>
    /// The event queue of the game
    /// </summary>
    protected IEventQueue Events => Provider.GetRequiredService<IEventQueue>();

    /// <summary>
    /// Constructor to build out the game
    /// </summary>
    protected UITestBase()
    {
      // The fake is registered before AddUI, whose TryAdd then keeps it instead of the graphics device renderer
      Game = new MockComponentSystemGame(services => services
        .AddSingleton<IUITextureRenderer>(Renderer)
        .AddUI()
        .AddComponentUI());
      Game.AddTextureFont("Default");
      Provider.AddUILayout();
    }

    /// <summary>
    /// A style that uses the test font
    /// </summary>
    protected static Style TextStyle() => new Style() { TextureFont = "Default" };

    /// <summary>
    /// Runs a layout pass at the given screen size and lets the position system and style updates catch up
    /// </summary>
    protected void Layout(int width = ScreenSize, int height = ScreenSize)
    {
      Events.DispatchEvent(new UIUpdateEvent() { Size = new Size(width, height) });
      Tick(3);
    }

    /// <summary>
    /// Runs the given number of frames
    /// </summary>
    protected void Tick(int frames = 1)
    {
      for (var i = 0; i < frames; ++i)
        Game.NextTick();
    }

    /// <summary>
    /// The bounds layout gave the entity, relative to its parent's content area
    /// </summary>
    protected static Rectangle Bounds(IEntity entity) => entity.GetAddon<BoundsAddon>().Bounds;

    /// <summary>
    /// The screen position of the entity
    /// </summary>
    protected static Vector2 Position(IEntity entity) => entity.GetAddon<PositionAddon>().Position;

    /// <inheritdoc />
    public virtual void Dispose()
    {
      Game.Dispose();
    }
  }
}
