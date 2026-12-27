using BlueJay.Networking.Steam.Services;
using Steamworks;
using Steamworks.Data;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// Steam's leaderboards through Facepunch.Steamworks
/// </summary>
internal sealed class FacepunchSteamLeaderboardsApi : ISteamLeaderboardsApi
{
  /// <inheritdoc />
  public async Task<object?> FindAsync(string name)
    => await SteamUserStats.FindLeaderboardAsync(name).ConfigureAwait(false);

  /// <inheritdoc />
  public async Task<object?> FindOrCreateAsync(string name, SteamLeaderboardSort sort, SteamLeaderboardDisplay display)
    => await SteamUserStats.FindOrCreateLeaderboardAsync(name,
      sort == SteamLeaderboardSort.LowestFirst ? LeaderboardSort.Ascending : LeaderboardSort.Descending,
      display switch
      {
        SteamLeaderboardDisplay.Seconds => LeaderboardDisplay.TimeSeconds,
        SteamLeaderboardDisplay.Milliseconds => LeaderboardDisplay.TimeMilliSeconds,
        _ => LeaderboardDisplay.Numeric
      }).ConfigureAwait(false);

  /// <inheritdoc />
  public int GetEntryCount(object leaderboard) => ((Leaderboard)leaderboard).EntryCount;

  /// <inheritdoc />
  public async Task<SteamScoreUpload?> UploadAsync(object leaderboard, int score, bool keepBest)
  {
    var board = (Leaderboard)leaderboard;
    var update = await (keepBest ? board.SubmitScoreAsync(score) : board.ReplaceScore(score)).ConfigureAwait(false);
    return update is { } x ? new SteamScoreUpload(x.Changed, ToRank(x.NewGlobalRank), ToRank(x.OldGlobalRank)) : null;
  }

  /// <inheritdoc />
  public async Task<SteamScore[]> DownloadTopAsync(object leaderboard, int count, int firstRank)
    => Read(await ((Leaderboard)leaderboard).GetScoresAsync(count, firstRank).ConfigureAwait(false));

  /// <inheritdoc />
  public async Task<SteamScore[]> DownloadAroundPlayerAsync(object leaderboard, int above, int below)
    => Read(await ((Leaderboard)leaderboard).GetScoresAroundUserAsync(-above, below).ConfigureAwait(false));

  /// <inheritdoc />
  public async Task<SteamScore[]> DownloadFriendsAsync(object leaderboard)
    => Read(await ((Leaderboard)leaderboard).GetScoresFromFriendsAsync().ConfigureAwait(false));

  /// <summary>
  /// Steam uses 0 for no rank
  /// </summary>
  private static int? ToRank(int rank) => rank > 0 ? rank : null;

  /// <summary>
  /// Reads what was downloaded, leaving out entries Steam could not give. Facepunch gives null when there are none at all
  /// </summary>
  private static SteamScore[] Read(LeaderboardEntry[]? entries)
    => entries == null ? [] : entries.Where(x => x.User.Id.IsValid)
      .Select(x => new SteamScore(x.GlobalRank, new SteamUserId(x.User.Id), x.Score)).ToArray();
}
