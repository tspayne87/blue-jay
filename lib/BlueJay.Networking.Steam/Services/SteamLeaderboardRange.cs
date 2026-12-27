namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// Which entries of a leaderboard were downloaded
/// </summary>
public enum SteamLeaderboardRange
{
  /// <summary>
  /// Entries by rank, see <see cref="ISteamLeaderboards.DownloadTop"/>
  /// </summary>
  Top,

  /// <summary>
  /// The entries around the player's own, see <see cref="ISteamLeaderboards.DownloadAroundPlayer"/>
  /// </summary>
  AroundPlayer,

  /// <summary>
  /// The entries of the player and their friends, see <see cref="ISteamLeaderboards.DownloadFriends"/>
  /// </summary>
  Friends
}
