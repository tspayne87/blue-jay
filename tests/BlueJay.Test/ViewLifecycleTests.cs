using BlueJay.Component.System;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Core.Interfaces;
using BlueJay.Events;
using BlueJay.Interfaces;
using BlueJay.Views;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Test
{
  /// <summary>
  /// Tests for adding and removing systems and for disposing views and their scopes
  /// </summary>
  public class ViewLifecycleTests
  {
    /// <summary>
    /// Counts what happens to the systems and views it is handed to
    /// </summary>
    public class Tracker
    {
      public int Updates;
      public int Draws;
      public int SystemDisposes;
      public int Enters;
      public int Leaves;
      public IServiceProvider? ViewProvider;
    }

    public class CountingSystem : IUpdateSystem, IDrawSystem, IDisposable
    {
      private readonly Tracker _tracker;
      public CountingSystem(Tracker tracker) => _tracker = tracker;
      public void OnUpdate() => ++_tracker.Updates;
      public void OnDraw() => ++_tracker.Draws;
      public void Dispose() => ++_tracker.SystemDisposes;
    }

    public class FirstView : View
    {
      private readonly Tracker _tracker;
      public FirstView(Tracker tracker) => _tracker = tracker;

      protected override void ConfigureProvider(IServiceProvider serviceProvider)
      {
        _tracker.ViewProvider = serviceProvider;
        serviceProvider.AddSystem<CountingSystem>(_tracker);
      }

      public override void Enter() => ++_tracker.Enters;
      public override void Leave() => ++_tracker.Leaves;
    }

    public class SecondView : View
    {
      protected override void ConfigureProvider(IServiceProvider serviceProvider) { }
    }

    private readonly Tracker _tracker = new Tracker();
    private readonly ServiceProvider _root;

    public ViewLifecycleTests()
    {
      _root = new ServiceCollection()
        .AddSingleton<IDeltaService>(new DeltaService())
        .AddSingleton(_tracker)
        .AddBlueJayEvents()
        .AddBlueJaySystem()
        .AddBlueJay()
        .BuildServiceProvider();
    }

    [Fact]
    public void AddedSystemUpdatesAndDraws()
    {
      var view = _root.SetStartView<FirstView>();
      view.Update();
      view.Draw();

      Assert.Equal(1, _tracker.Updates);
      Assert.Equal(1, _tracker.Draws);
    }

    [Fact]
    public void RemoveSystemStopsUpdatesAndDrawsAndDisposesIt()
    {
      var view = _root.SetStartView<FirstView>();

      Assert.True(_tracker.ViewProvider!.RemoveSystem<CountingSystem>());
      view.Update();
      view.Draw();

      Assert.Equal(0, _tracker.Updates);
      Assert.Equal(0, _tracker.Draws);
      Assert.Equal(1, _tracker.SystemDisposes);
      Assert.False(_tracker.ViewProvider!.RemoveSystem<CountingSystem>());
    }

    [Fact]
    public void RemovedSystemCanBeAddedAgain()
    {
      var view = _root.SetStartView<FirstView>();
      _tracker.ViewProvider!.RemoveSystem<CountingSystem>();
      _tracker.ViewProvider!.AddSystem<CountingSystem>(_tracker);

      view.Update();
      Assert.Equal(1, _tracker.Updates);
    }

    [Fact]
    public void DisposingAViewDisposesItsSystems()
    {
      var view = _root.SetStartView<FirstView>();
      view.Dispose();

      Assert.Equal(1, _tracker.SystemDisposes);

      // Updating a disposed view does nothing
      view.Update();
      Assert.Equal(0, _tracker.Updates);
    }

    [Fact]
    public void DisposingTheRootProviderDisposesEveryView()
    {
      _root.SetStartView<FirstView>();
      _root.SetStartView<SecondView>();

      _root.Dispose();

      Assert.Equal(1, _tracker.SystemDisposes);
    }

    [Fact]
    public void SettingTheCurrentViewAgainDoesNotLeaveAndReenterIt()
    {
      _root.SetStartView<FirstView>();
      _root.SetStartView<FirstView>();

      Assert.Equal(1, _tracker.Enters);
      Assert.Equal(0, _tracker.Leaves);
    }

    [Fact]
    public void InitializingAViewTwiceThrows()
    {
      var view = new SecondView();
      view.Initialize(_root);
      Assert.Throws<InvalidOperationException>(() => view.Initialize(_root));
    }
  }
}
