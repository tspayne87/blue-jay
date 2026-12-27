using BlueJay.Networking.Steam.Events;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Tests for which view gets Steam's callbacks as events
/// </summary>
public class SteamSystemTests
{
  [Fact]
  public void CallbacksOnlyReachTheCurrentView()
  {
    using var game = new SteamGame();
    var first = game.Root.SetStartView<FirstView>();
    game.Frames();
    var second = game.Root.SetStartView<SecondView>();

    game.Client.Waiting.Enqueue(x => x.RaiseOverlay(true));
    game.Frames();
    Assert.True(Assert.IsType<SteamOverlayEvent>(Assert.Single(second.Events)).Active);

    // Going back does not bring the event along, the session still knows
    game.Root.SetStartView<FirstView>();
    game.Frames();
    Assert.Empty(first.Events);
    Assert.True(game.Session.IsOverlayActive);
  }

  [Fact]
  public void StateIsKeptWhenNobodyListens()
  {
    using var game = new SteamGame();
    game.Client.Waiting.Enqueue(x => x.RaiseConnection(false));
    game.Client.RunCallbacks(); // Outside of a view

    Assert.False(game.Session.IsConnected);
  }

  [Fact]
  public void RepeatedStatesAreSentOnce()
  {
    using var game = new SteamGame();
    var view = game.Root.SetStartView<FirstView>();
    game.Client.Waiting.Enqueue(x => x.RaiseConnection(true));
    game.Client.Waiting.Enqueue(x => x.RaiseConnection(false));
    game.Client.Waiting.Enqueue(x => x.RaiseConnection(false));
    game.Frames();

    Assert.False(Assert.IsType<SteamConnectionEvent>(Assert.Single(view.Events)).Connected);
  }

  [Fact]
  public void CallbackErrorsBecomeEvents()
  {
    using var game = new SteamGame();
    var view = game.Root.SetStartView<FirstView>();
    var error = new Exception("broken");
    game.Client.Waiting.Enqueue(x => x.RaiseFailure(error));
    game.Frames();

    Assert.Same(error, Assert.IsType<SteamErrorEvent>(Assert.Single(view.Events)).Exception);
  }
}
