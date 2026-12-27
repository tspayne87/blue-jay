namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// How Steam shows the scores of a leaderboard on its own pages
/// </summary>
public enum SteamLeaderboardDisplay
{
  /// <summary>
  /// A number
  /// </summary>
  Number,

  /// <summary>
  /// A time, the score is in seconds
  /// </summary>
  Seconds,

  /// <summary>
  /// A time, the score is in milliseconds
  /// </summary>
  Milliseconds
}
