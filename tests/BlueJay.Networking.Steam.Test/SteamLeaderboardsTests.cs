using BlueJay.Events;
using BlueJay.Networking.Steam.Events;
using BlueJay.Networking.Steam.Internal;
using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Tests for finding, uploading to and downloading from leaderboards
/// </summary>
public class SteamLeaderboardsTests : IDisposable
{
  private readonly SteamGame _game = new SteamGame();
  private readonly FirstView _view;
  private FakeSteamLeaderboards Steam => _game.Leaderboards;
  private ISteamLeaderboards Boards => _view.Leaderboards;

  public SteamLeaderboardsTests() => _view = _game.Root.SetStartView<FirstView>();

  public void Dispose() => _game.Dispose();

  /// <summary>
  /// Finds a leaderboard and forgets the events and questions that took
  /// </summary>
  private SteamLeaderboard Find(string name = "Points")
  {
    Assert.True(Boards.FindOrCreate(name, SteamLeaderboardSort.HighestFirst));
    _game.Frames();
    var found = Assert.IsType<SteamLeaderboardFoundEvent>(Assert.Single(_view.Events));
    Assert.True(found.Success);
    _view.Events.Clear();
    Steam.Asked.Clear();
    return found.Leaderboard;
  }

  private T Answer<T>()
  {
    _game.Frames();
    return Assert.IsType<T>(Assert.Single(_view.Events));
  }

  [Fact]
  public void FindingAgainGivesTheSameLeaderboard()
  {
    var first = Find();
    Assert.Equal("Points", first.Name);
    Assert.True(Boards.Find("Points"));
    Assert.Same(first, Answer<SteamLeaderboardFoundEvent>().Leaderboard);
  }

  [Fact]
  public void MissingLeaderboardIsReported()
  {
    Assert.True(Boards.Find("Missing"));
    var evt = Answer<SteamLeaderboardFoundEvent>();
    Assert.False(evt.Success);
    Assert.Equal("Missing", evt.Name);
  }

  [Fact]
  public void CreatePassesOnHowItIsSet()
  {
    Boards.FindOrCreate("Times", SteamLeaderboardSort.LowestFirst, SteamLeaderboardDisplay.Milliseconds);
    Assert.Equal("create Times LowestFirst Milliseconds", Assert.Single(Steam.Asked));
  }

  [Fact]
  public void UploadIsAnsweredWithTheRanks()
  {
    var board = Find();
    Assert.True(Boards.Upload(board, 50));
    Steam.Upload.SetResult(new SteamScoreUpload(true, 1, null));

    var evt = Answer<SteamScoreUploadedEvent>();
    Assert.Same(board, evt.Leaderboard);
    Assert.True(evt.Success && evt.Changed);
    Assert.Equal((50, 1, null), (evt.Score, evt.Rank, evt.PreviousRank));
    Assert.Equal("upload 50 True", Assert.Single(Steam.Asked));
  }

  [Fact]
  public void FailedUploadIsReported()
  {
    Boards.Upload(Find(), 50, keepBest: false);
    Steam.Upload.SetResult(null);

    var evt = Answer<SteamScoreUploadedEvent>();
    Assert.False(evt.Success || evt.Changed);
    Assert.Equal((50, null, null), (evt.Score, evt.Rank, evt.PreviousRank));
  }

  [Fact]
  public void EntriesHaveNamesAndTheTotal()
  {
    var board = Find();
    Steam.Total = 100;
    Assert.True(Boards.DownloadTop(board, 2));
    Steam.Download.SetResult(FakeSteamLeaderboards.Scores);

    var evt = Answer<SteamLeaderboardEntriesEvent>();
    Assert.True(evt.Success);
    Assert.Equal((SteamLeaderboardRange.Top, 100), (evt.Range, evt.TotalEntries));
    Assert.Equal([new SteamLeaderboardEntry(1, new SteamUserId(7), "Robin", 50), new SteamLeaderboardEntry(2, new SteamUserId(8), "Robin", 40)], evt.Entries);
  }

  [Fact]
  public void EveryRangeAsksForItsOwnEntries()
  {
    var board = Find();
    Steam.Download.SetResult(FakeSteamLeaderboards.Scores);
    Boards.DownloadTop(board, 20, 11);
    Boards.DownloadAroundPlayer(board, 3, 4);
    Boards.DownloadFriends(board);
    _game.Frames();

    Assert.Equal(["top 20 11", "around 3 4", "friends"], Steam.Asked);
    Assert.Equal([SteamLeaderboardRange.Top, SteamLeaderboardRange.AroundPlayer, SteamLeaderboardRange.Friends],
      _view.Events.Cast<SteamLeaderboardEntriesEvent>().Select(x => x.Range));
  }

  [Theory]
  [InlineData(2, 1, false)] // There is a first entry, so getting none means it failed
  [InlineData(0, 1, true)]
  [InlineData(2, 3, true)]
  public void NoEntriesIsOnlyAFailureWhenThereShouldBeSome(int total, int firstRank, bool success)
  {
    var board = Find();
    Steam.Total = total;
    Boards.DownloadTop(board, 10, firstRank);
    Steam.Download.SetResult([]);

    var evt = Answer<SteamLeaderboardEntriesEvent>();
    Assert.Equal(success, evt.Success);
    Assert.Empty(evt.Entries);
  }

  [Fact]
  public void DownloadThatThrowsIsReported()
  {
    Boards.DownloadFriends(Find());
    Steam.Download.SetException(new Exception("broken"));
    _game.Frames();

    Assert.Collection(_view.Events,
      x => Assert.Equal("broken", Assert.IsType<SteamErrorEvent>(x).Exception.Message),
      x => Assert.False(Assert.IsType<SteamLeaderboardEntriesEvent>(x).Success));
  }

  [Fact]
  public void ListenersCanFollowOneLeaderboard()
  {
    var points = Find();
    var times = Find("Times");
    var heard = new List<SteamLeaderboard>();
    _view.Services.AddEventListener<SteamLeaderboardEntriesEvent>(x => { heard.Add(x.Leaderboard); return true; }, times);

    Steam.Download.SetResult(FakeSteamLeaderboards.Scores);
    Boards.DownloadTop(points);
    Boards.DownloadTop(times);
    _game.Frames();

    Assert.Same(times, Assert.Single(heard));
    Assert.Equal(2, _view.Events.Count);
  }

  [Fact]
  public void AnswerWaitsForTheViewThatAsked()
  {
    var board = Find();
    Boards.DownloadTop(board);
    var second = _game.Root.SetStartView<SecondView>();
    Steam.Download.SetResult(FakeSteamLeaderboards.Scores);
    _game.Frames();
    Assert.Empty(second.Events);

    _game.Root.SetStartView<FirstView>();
    Answer<SteamLeaderboardEntriesEvent>();
  }

  [Fact]
  public void DisposedViewGetsNoAnswer()
  {
    Boards.DownloadTop(Find());
    var second = _game.Root.SetStartView<SecondView>();
    _view.Dispose();
    Steam.Download.SetResult(FakeSteamLeaderboards.Scores);
    _game.Frames();

    Assert.Empty(_view.Events);
    Assert.Empty(second.Events);
  }

  [Fact]
  public void ClosingSteamFailsWaitingRequests()
  {
    Boards.Upload(Find(), 50);
    _game.Client.Waiting.Enqueue(x => x.RaiseClosed());
    _game.Frames();
    Assert.False(Assert.Single(_view.Events.OfType<SteamScoreUploadedEvent>()).Success);
  }

  [Fact]
  public void OneViewCanUseWhatAnotherFound()
  {
    var board = Find();
    var second = _game.Root.SetStartView<SecondView>();
    second.Leaderboards.DownloadTop(board);
    Steam.Download.SetResult(FakeSteamLeaderboards.Scores);
    _game.Frames();

    Assert.Same(board, Assert.IsType<SteamLeaderboardEntriesEvent>(Assert.Single(second.Events)).Leaderboard);
  }

  [Fact]
  public void NothingIsAskedWithoutSteam()
  {
    var board = Find();
    _game.Session.Dispose();

    Assert.False(Boards.Find("Points") || Boards.FindOrCreate("Points", SteamLeaderboardSort.HighestFirst) || Boards.Upload(board, 1)
      || Boards.DownloadTop(board) || Boards.DownloadAroundPlayer(board) || Boards.DownloadFriends(board));
    Assert.Empty(Steam.Asked);
  }

  [Fact]
  public void MistakesThrow()
  {
    var board = Find();
    Assert.Throws<ArgumentException>(() => Boards.Find(""));
    Assert.Throws<ArgumentException>(() => Boards.Upload(new SteamLeaderboard("Points"), 1));
    Assert.Throws<ArgumentOutOfRangeException>(() => Boards.DownloadTop(board, 0));
    Assert.Throws<ArgumentOutOfRangeException>(() => Boards.DownloadTop(board, 1, 0));
    Assert.Throws<ArgumentOutOfRangeException>(() => Boards.DownloadAroundPlayer(board, -1));
  }
}
