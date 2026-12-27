using BlueJay.Networking.Steam.Events;
using BlueJay.Networking.Steam.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Tests for stats and achievements
/// </summary>
public class SteamStatsTests : IDisposable
{
  private readonly SteamGame _game = new SteamGame();
  private readonly FakeSteamStats _steam;
  private readonly ISteamStats _stats;

  public SteamStatsTests()
  {
    _steam = _game.Stats;
    _steam.Client = _game.Client;
    _stats = _game.Root.GetRequiredService<ISteamStats>();
  }

  public void Dispose() => _game.Dispose();

  [Fact]
  public void UnlockSendsBothEvents()
  {
    var view = _game.Root.SetStartView<FirstView>();
    Assert.True(_stats.Unlock("FIRST"));
    _game.Frames();

    Assert.Collection(view.Events,
      x => Assert.True(Assert.IsType<SteamStatsStoredEvent>(x).Success),
      x =>
      {
        var evt = Assert.IsType<SteamAchievementStoredEvent>(x);
        Assert.Equal("FIRST", evt.Name);
        Assert.True(evt.IsUnlocked);
      });
    Assert.True(_stats.IsUnlocked("FIRST"));
    Assert.False(_stats.IsUnlocked("SECOND"));
  }

  [Fact]
  public void UnlockingAgainDoesNotStoreAgain()
  {
    Assert.True(_stats.Unlock("FIRST"));
    Assert.True(_stats.Unlock("FIRST"));
    Assert.Equal(1, _steam.Stores);
  }

  [Fact]
  public void UnknownAchievementIsRefusedWithoutStoring()
  {
    Assert.False(_stats.Unlock("MISSING"));
    Assert.False(_stats.Clear("MISSING"));
    Assert.False(_stats.IsUnlocked("MISSING"));
    Assert.Equal(0, _steam.Stores);
  }

  [Fact]
  public void FailedStoreIsReported()
  {
    _steam.StoreWorks = false;
    Assert.False(_stats.Unlock("FIRST"));
    Assert.False(_stats.Store());
  }

  [Fact]
  public void ClearTakesItAwayAndStores()
  {
    _stats.Unlock("FIRST");
    Assert.True(_stats.Clear("FIRST"));
    Assert.False(_stats.IsUnlocked("FIRST"));
    Assert.Equal(2, _steam.Stores);
  }

  [Fact]
  public void StatsAreOnlyStoredWhenAsked()
  {
    Assert.True(_stats.Set("Wins", 2));
    Assert.True(_stats.Add("Wins"));
    Assert.True(_stats.Set("Distance", 1.5f));
    Assert.True(_stats.Add("Distance", 0.5f));

    Assert.Equal(3, _stats.GetInt("Wins"));
    Assert.Equal(2f, _stats.GetFloat("Distance"));
    Assert.Equal(0, _steam.Stores);
    Assert.True(_stats.Store());
    Assert.Equal(1, _steam.Stores);
  }

  [Fact]
  public void WrongKindOfStatIsRefused()
  {
    Assert.False(_stats.Set("Distance", 1));
    Assert.False(_stats.Add("Wins", 1f));
    Assert.False(_stats.Add("Missing"));
  }

  [Theory]
  [InlineData(0, 10, false)]
  [InlineData(-1, 10, false)]
  [InlineData(10, 10, false)]
  [InlineData(11, 10, false)]
  [InlineData(1, 0, false)]
  [InlineData(9, 10, true)]
  public void ProgressIsOnlyShownWhenPartWay(int current, int max, bool shown)
  {
    Assert.Equal(shown, _stats.ShowProgress("FIRST", current, max));
    Assert.Equal(shown ? 1 : 0, _steam.Shown.Count);
  }

  [Fact]
  public void ProgressEventIsNotAnUnlock()
  {
    var evt = new SteamAchievementStoredEvent("FIRST", 9, 10);
    Assert.False(evt.IsUnlocked);
  }

  [Fact]
  public void ResetStores()
  {
    Assert.True(_stats.ResetAll(true));
    Assert.Equal(1, _steam.Stores);
  }

  [Fact]
  public void NothingReachesSteamWithoutAConnection()
  {
    _game.Session.Dispose();

    Assert.Equal(0, _stats.GetInt("Wins"));
    Assert.Equal(0, _stats.GetFloat("Distance"));
    Assert.Empty(_stats.GetAchievements());
    Assert.False(_stats.Set("Wins", 1) || _stats.Set("Distance", 1f) || _stats.Add("Wins") || _stats.Add("Distance", 1f)
      || _stats.Store() || _stats.IsUnlocked("FIRST") || _stats.Unlock("FIRST") || _stats.Clear("FIRST")
      || _stats.ShowProgress("FIRST", 1, 2) || _stats.ResetAll(false));
    Assert.Equal(0, _steam.Calls);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void EmptyNamesAreAMistakeWithOrWithoutSteam(bool connected)
  {
    if (!connected)
      _game.Session.Dispose();
    Assert.Throws<ArgumentException>(() => _stats.Unlock(""));
    Assert.Throws<ArgumentException>(() => _stats.GetInt(""));
  }

  [Fact]
  public void StoredEventsOnlyReachTheCurrentView()
  {
    var first = _game.Root.SetStartView<FirstView>();
    var second = _game.Root.SetStartView<SecondView>();
    _stats.Store();
    _game.Frames();

    Assert.IsType<SteamStatsStoredEvent>(Assert.Single(second.Events));
    _game.Root.SetStartView<FirstView>();
    _game.Frames();
    Assert.Empty(first.Events);
  }
}
