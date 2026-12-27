namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// Which scores are at the top of a leaderboard
/// </summary>
public enum SteamLeaderboardSort
{
  /// <summary>
  /// The highest score is first, such as for points
  /// </summary>
  HighestFirst,

  /// <summary>
  /// The lowest score is first, such as for times
  /// </summary>
  LowestFirst
}
