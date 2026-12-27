using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// A score on a leaderboard as Steam gives it
/// </summary>
internal readonly record struct SteamScore(int Rank, SteamUserId UserId, int Score);

/// <summary>
/// How uploading a score went, ranks are null when Steam gave none
/// </summary>
internal sealed record SteamScoreUpload(bool Changed, int? Rank, int? PreviousRank);

/// <summary>
/// Steam's leaderboards, only to be used while Steam is available. Facepunch's classes are not mockable, this lets tests
/// replace them. The tasks can finish on any thread. A leaderboard is passed around as whatever Steam knows it by
/// </summary>
internal interface ISteamLeaderboardsApi
{
  /// <summary>
  /// Finds a leaderboard
  /// </summary>
  /// <returns>Will return what Steam knows it by, null if there is none</returns>
  Task<object?> FindAsync(string name);

  /// <summary>
  /// Finds or makes a leaderboard
  /// </summary>
  /// <returns>Will return what Steam knows it by, null if that failed</returns>
  Task<object?> FindOrCreateAsync(string name, SteamLeaderboardSort sort, SteamLeaderboardDisplay display);

  /// <summary>
  /// How many entries a leaderboard has, as of the last answer about it
  /// </summary>
  int GetEntryCount(object leaderboard);

  /// <summary>
  /// Uploads a score
  /// </summary>
  /// <returns>Will return how it went, null if it failed</returns>
  Task<SteamScoreUpload?> UploadAsync(object leaderboard, int score, bool keepBest);

  /// <summary>
  /// Downloads entries by rank
  /// </summary>
  /// <returns>Will return the entries, empty if there are none or it failed</returns>
  Task<SteamScore[]> DownloadTopAsync(object leaderboard, int count, int firstRank);

  /// <summary>
  /// Downloads the entries around the player's own
  /// </summary>
  /// <returns>Will return the entries, empty if there are none or it failed</returns>
  Task<SteamScore[]> DownloadAroundPlayerAsync(object leaderboard, int above, int below);

  /// <summary>
  /// Downloads the entries of the player and their friends
  /// </summary>
  /// <returns>Will return the entries, empty if there are none or it failed</returns>
  Task<SteamScore[]> DownloadFriendsAsync(object leaderboard);
}
