using BlueJay.Networking.Steam.Events;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Tests for starting, using and ending the connection to Steam
/// </summary>
public class SteamSessionTests
{
  private static SteamSession Start(FakeSteamClient client, bool restart = false)
    => new SteamSession(new SteamOptions { AppId = 480, RestartThroughSteam = restart }, client);

  [Fact]
  public void ReadySessionHasTheUsersValues()
  {
    using var session = Start(new FakeSteamClient());

    Assert.True(session.IsReady);
    Assert.Null(session.StatusMessage);
    Assert.Equal(480u, session.AppId);
    Assert.Equal(new SteamUserId(76561190000000001), session.UserId);
    Assert.Equal("Jay", session.UserName);
    Assert.Equal("english", session.Language);
    Assert.True(session.IsConnected);
    Assert.False(session.IsOverlayActive);
  }

  [Fact]
  public void RestartIsOnlyAskedForWhenTurnedOn()
  {
    var client = new FakeSteamClient { Restart = true };
    using var session = Start(client);

    Assert.Equal(0, client.Restarts);
    Assert.True(session.IsReady);
  }

  [Fact]
  public void RestartDoesNotConnect()
  {
    var client = new FakeSteamClient { Restart = true };
    using var session = Start(client, restart: true);

    Assert.Equal(SteamStatus.RestartRequired, session.Status);
    Assert.Equal(0, client.Starts);
  }

  [Fact]
  public void StartedBySteamConnects()
  {
    using var session = Start(new FakeSteamClient(), restart: true);
    Assert.True(session.IsReady);
  }

  [Theory]
  [InlineData(typeof(Exception))]
  [InlineData(typeof(DllNotFoundException))]
  public void FailedStartIsAStatusAndNothingThrows(Type error)
  {
    var client = new FakeSteamClient { StartError = (Exception)Activator.CreateInstance(error, "no steam")! };
    using var game = new SteamGame(client);
    var view = game.Root.SetStartView<FirstView>();
    game.Frames();

    Assert.Equal(SteamStatus.Failed, game.Session.Status);
    Assert.Equal("no steam", game.Session.StatusMessage);
    Assert.Equal("", game.Session.UserName);
    Assert.Equal("", game.Session.Language);
    Assert.False(game.Session.UserId.IsValid);
    Assert.False(game.Session.IsConnected);
    Assert.Equal(0, client.Runs);
    Assert.Empty(view.Events);

    game.Session.Dispose();
    Assert.Equal(0, client.Stops);
  }

  [Fact]
  public void FailureAfterConnectingDisconnects()
  {
    var client = new FakeSteamClient { UserError = new Exception("no user") };
    using var session = Start(client);

    Assert.Equal(SteamStatus.Failed, session.Status);
    Assert.Equal(1, client.Stops);
  }

  [Fact]
  public void StartingTwiceThrowsAndKeepsTheFirst()
  {
    var client = new FakeSteamClient();
    using var session = Start(client);

    Assert.Throws<InvalidOperationException>(() => Start(client));
    Assert.True(session.IsReady);
    Assert.Equal(0, client.Stops);
  }

  [Fact]
  public void AppIdIsRequired()
    => Assert.Throws<ArgumentException>(() => new SteamSession(new SteamOptions { AppId = 0 }, new FakeSteamClient()));

  [Fact]
  public void DisposeStopsOnceAndLetsGoOfTheClient()
  {
    var client = new FakeSteamClient();
    var session = Start(client);
    session.Dispose();
    session.Dispose();

    Assert.Equal(1, client.Stops);
    Assert.Equal(SteamStatus.Closed, session.Status);
    Assert.Equal("", session.UserName);
    Assert.False(client.HasSubscribers);
  }

  [Fact]
  public void SteamStaysUpUntilTheViewsAreGone()
  {
    var game = new SteamGame();
    var readyInLeave = false;
    game.Root.SetStartView<FirstView>().OnLeave = () => readyInLeave = game.Session.IsReady;

    game.Root.Dispose();
    Assert.True(readyInLeave);
    Assert.Equal(0, game.Client.Stops); // The caller owns the session, not the service provider

    game.Session.Dispose();
    Assert.Equal(1, game.Client.Stops);
  }

  [Fact]
  public void ClosingSteamClearsTheSessionAndTellsTheView()
  {
    using var game = new SteamGame();
    var view = game.Root.SetStartView<FirstView>();
    game.Client.Waiting.Enqueue(x => x.RaiseOverlay(true));
    game.Frames();
    view.Events.Clear();

    game.Client.Waiting.Enqueue(x => x.RaiseClosed());
    game.Frames();

    Assert.Equal(SteamStatus.Closed, game.Session.Status);
    Assert.False(game.Session.IsOverlayActive);
    Assert.False(game.Session.IsConnected);
    Assert.Collection(view.Events,
      x => Assert.False(Assert.IsType<SteamOverlayEvent>(x).Active),
      x => Assert.False(Assert.IsType<SteamConnectionEvent>(x).Connected),
      x => Assert.IsType<SteamShutdownEvent>(x));

    var runs = game.Client.Runs;
    game.Frames();
    game.Session.Dispose();
    Assert.Equal(runs, game.Client.Runs);
    Assert.Equal(0, game.Client.Stops); // Steam is already gone
  }
}
