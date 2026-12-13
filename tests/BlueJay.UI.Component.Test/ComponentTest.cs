using BlueJay.Moq;
using System;

namespace BlueJay.UI.Component.Test
{
  /// <summary>
  /// Base for component tests: a mock game with the component services added
  /// </summary>
  public abstract class ComponentTest : IDisposable
  {
    /// <summary>
    /// The mock game
    /// </summary>
    protected readonly MockComponentSystemGame _game = new MockComponentSystemGame(services => services.AddComponentUI());

    /// <inheritdoc />
    public virtual void Dispose()
    {
      _game.Dispose();
    }
  }
}
