using BlueJay.Component.System;
using BlueJay.Component.System.Interfaces;
using BlueJay.Moq;

namespace BlueJay.Common.Test
{
  /// <summary>
  /// Gives each test a fresh mock game so tests do not depend on each other
  /// </summary>
  public abstract class SystemTestBase : IDisposable
  {
    protected MockComponentSystemGame Game { get; } = new MockComponentSystemGame();

    protected IServiceProvider Provider => Game.Provider;

    protected IEntity AddEntity(params Action<IEntity>[] setup)
    {
      var entity = Provider.AddEntity();
      foreach (var action in setup)
        action(entity);
      return entity;
    }

    public void Dispose() => Game.Dispose();
  }
}
