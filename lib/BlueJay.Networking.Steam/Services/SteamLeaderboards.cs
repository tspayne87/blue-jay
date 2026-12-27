using BlueJay.Events.Interfaces;
using BlueJay.Networking.Steam.Events;
using BlueJay.Networking.Steam.Internal;

namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// Leaderboards for one view, does nothing while Steam is not available
/// </summary>
internal sealed class SteamLeaderboards : ISteamLeaderboards
{
  /// <summary>
  /// Steam's leaderboards
  /// </summary>
  private readonly ISteamLeaderboardsApi _leaderboards;

  /// <summary>
  /// Used for the names of the users on a leaderboard
  /// </summary>
  private readonly ISteamFriendsApi _friends;

  /// <summary>
  /// Makes the requests
  /// </summary>
  private readonly SteamRequests _requests;

  /// <summary>
  /// The event queue of the view, answers go to it
  /// </summary>
  private readonly IEventQueue _queue;

  /// <summary>
  /// The leaderboards this view found, so events about one always have the same target
  /// </summary>
  private readonly Dictionary<string, SteamLeaderboard> _found = new Dictionary<string, SteamLeaderboard>();

  /// <summary>
  /// Constructor to inject everything the service works with
  /// </summary>
  /// <param name="leaderboards">Steam's leaderboards</param>
  /// <param name="friends">Steam's friends</param>
  /// <param name="requests">Makes the requests</param>
  /// <param name="queue">The event queue of the view</param>
  public SteamLeaderboards(ISteamLeaderboardsApi leaderboards, ISteamFriendsApi friends, SteamRequests requests, IEventQueue queue)
  {
    _leaderboards = leaderboards;
    _friends = friends;
    _requests = requests;
    _queue = queue;
  }

  /// <inheritdoc />
  public bool Find(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return RunFind(name, () => _leaderboards.FindAsync(name));
  }

  /// <inheritdoc />
  public bool FindOrCreate(string name, SteamLeaderboardSort sort, SteamLeaderboardDisplay display = SteamLeaderboardDisplay.Number)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return RunFind(name, () => _leaderboards.FindOrCreateAsync(name, sort, display));
  }

  /// <inheritdoc />
  public bool Upload(SteamLeaderboard leaderboard, int score, bool keepBest = true)
  {
    var handle = GetHandle(leaderboard);
    return _requests.Run(
      () => _leaderboards.UploadAsync(handle, score, keepBest),
      result => _queue.DispatchEvent(new SteamScoreUploadedEvent(leaderboard, score, result != null, result?.Changed ?? false, result?.Rank, result?.PreviousRank), leaderboard),
      () => _queue.DispatchEvent(new SteamScoreUploadedEvent(leaderboard, score, false, false, null, null), leaderboard));
  }

  /// <inheritdoc />
  public bool DownloadTop(SteamLeaderboard leaderboard, int count = 10, int firstRank = 1)
  {
    ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
    ArgumentOutOfRangeException.ThrowIfLessThan(firstRank, 1);
    var handle = GetHandle(leaderboard);
    return RunDownload(leaderboard, handle, SteamLeaderboardRange.Top, firstRank, () => _leaderboards.DownloadTopAsync(handle, count, firstRank));
  }

  /// <inheritdoc />
  public bool DownloadAroundPlayer(SteamLeaderboard leaderboard, int above = 5, int below = 5)
  {
    ArgumentOutOfRangeException.ThrowIfNegative(above);
    ArgumentOutOfRangeException.ThrowIfNegative(below);
    var handle = GetHandle(leaderboard);
    return RunDownload(leaderboard, handle, SteamLeaderboardRange.AroundPlayer, null, () => _leaderboards.DownloadAroundPlayerAsync(handle, above, below));
  }

  /// <inheritdoc />
  public bool DownloadFriends(SteamLeaderboard leaderboard)
  {
    var handle = GetHandle(leaderboard);
    return RunDownload(leaderboard, handle, SteamLeaderboardRange.Friends, null, () => _leaderboards.DownloadFriendsAsync(handle));
  }

  /// <summary>
  /// What Steam knows a leaderboard by
  /// </summary>
  private static object GetHandle(SteamLeaderboard leaderboard)
  {
    ArgumentNullException.ThrowIfNull(leaderboard);
    return leaderboard.Handle ?? throw new ArgumentException("The leaderboard was not found through Steam", nameof(leaderboard));
  }

  /// <summary>
  /// Asks for a leaderboard and tells the view about it
  /// </summary>
  private bool RunFind(string name, Func<Task<object?>> find)
    => _requests.Run(find, handle =>
    {
      SteamLeaderboard? leaderboard = null;
      if (handle != null && !_found.TryGetValue(name, out leaderboard))
        _found.Add(name, leaderboard = new SteamLeaderboard(name) { Handle = handle });
      _queue.DispatchEvent(new SteamLeaderboardFoundEvent(name, leaderboard), leaderboard);
    }, () => _queue.DispatchEvent(new SteamLeaderboardFoundEvent(name, null)));

  /// <summary>
  /// Asks for entries and tells the view about them
  /// </summary>
  /// <param name="leaderboard">The leaderboard</param>
  /// <param name="handle">What Steam knows it by</param>
  /// <param name="range">Which entries are asked for</param>
  /// <param name="firstRank">A rank that must have an entry when the leaderboard is long enough, null if that is not known</param>
  /// <param name="download">Starts the download</param>
  private bool RunDownload(SteamLeaderboard leaderboard, object handle, SteamLeaderboardRange range, int? firstRank, Func<Task<SteamScore[]>> download)
    => _requests.Run(download, scores =>
    {
      var total = _leaderboards.GetEntryCount(handle);
      var entries = Array.ConvertAll(scores, x => new SteamLeaderboardEntry(x.Rank, x.UserId, _friends.GetUser(x.UserId).Name, x.Score));

      // Facepunch gives nothing both for a failed download and for no entries, only for a rank that exists it is clear which
      var success = entries.Length > 0 || firstRank == null || firstRank > total;
      _queue.DispatchEvent(new SteamLeaderboardEntriesEvent(leaderboard, range, entries, total, success), leaderboard);
    }, () => _queue.DispatchEvent(new SteamLeaderboardEntriesEvent(leaderboard, range, [], 0, false), leaderboard));
}
