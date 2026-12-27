using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Events;

/// <summary>
/// Sent when downloading entries ended, with the leaderboard as its target, see <see cref="ISteamLeaderboards.DownloadTop"/>
/// </summary>
/// <param name="leaderboard">The leaderboard</param>
/// <param name="range">Which entries were asked for</param>
/// <param name="entries">The entries, best first</param>
/// <param name="totalEntries">How many entries the whole leaderboard has</param>
/// <param name="success">If the download worked</param>
public sealed class SteamLeaderboardEntriesEvent(SteamLeaderboard leaderboard, SteamLeaderboardRange range, IReadOnlyList<SteamLeaderboardEntry> entries, int totalEntries, bool success)
{
  /// <summary>
  /// If the download worked. Around the player and for friends, a failure Steam reports looks the same as there being no
  /// entries, so then this is true with no <see cref="Entries"/>
  /// </summary>
  public bool Success { get; } = success;

  /// <summary>
  /// The leaderboard
  /// </summary>
  public SteamLeaderboard Leaderboard { get; } = leaderboard;

  /// <summary>
  /// Which entries were asked for
  /// </summary>
  public SteamLeaderboardRange Range { get; } = range;

  /// <summary>
  /// The entries, best first
  /// </summary>
  public IReadOnlyList<SteamLeaderboardEntry> Entries { get; } = entries;

  /// <summary>
  /// How many entries the whole leaderboard has
  /// </summary>
  public int TotalEntries { get; } = totalEntries;
}
