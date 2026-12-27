using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Events;

/// <summary>
/// Sent when uploading a score ended, with the leaderboard as its target, see <see cref="ISteamLeaderboards.Upload"/>
/// </summary>
/// <param name="leaderboard">The leaderboard</param>
/// <param name="score">The score that was uploaded</param>
/// <param name="success">If Steam answered</param>
/// <param name="changed">If the player's score on the leaderboard is now this one</param>
/// <param name="rank">The player's new rank, null when Steam gave none</param>
/// <param name="previousRank">The player's rank before, null when Steam gave none</param>
public sealed class SteamScoreUploadedEvent(SteamLeaderboard leaderboard, int score, bool success, bool changed, int? rank, int? previousRank)
{
  /// <summary>
  /// The leaderboard
  /// </summary>
  public SteamLeaderboard Leaderboard { get; } = leaderboard;

  /// <summary>
  /// The score that was uploaded
  /// </summary>
  public int Score { get; } = score;

  /// <summary>
  /// If Steam answered. A leaderboard that does not take scores from games also answers, with <see cref="Changed"/> false
  /// </summary>
  public bool Success { get; } = success;

  /// <summary>
  /// If the player's score on the leaderboard is now this one, false when their old score was better and kept
  /// </summary>
  public bool Changed { get; } = changed;

  /// <summary>
  /// The player's new rank, null when Steam gave none
  /// </summary>
  public int? Rank { get; } = rank;

  /// <summary>
  /// The player's rank before, null when Steam gave none, such as for a first score
  /// </summary>
  public int? PreviousRank { get; } = previousRank;
}
