namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// Leaderboards of the game. Find one first, then upload and download with it
/// </summary>
/// <remarks>
/// Every method asks Steam and is answered by an event in the view that asked. They return false, with no answer to follow,
/// without Steam. Each view has its own service, but a leaderboard one view found can be used by another.
/// </remarks>
public interface ISteamLeaderboards
{
  /// <summary>
  /// Finds a leaderboard, answered by <see cref="Events.SteamLeaderboardFoundEvent"/>. Finding one again gives the same object
  /// </summary>
  /// <param name="name">The leaderboard's name</param>
  /// <returns>Will return false without Steam</returns>
  bool Find(string name);

  /// <summary>
  /// Finds a leaderboard and makes it when it does not exist, answered by <see cref="Events.SteamLeaderboardFoundEvent"/>
  /// </summary>
  /// <param name="name">The leaderboard's name</param>
  /// <param name="sort">Which scores come first, not used for one that exists</param>
  /// <param name="display">How Steam shows the scores, not used for one that exists</param>
  /// <returns>Will return false without Steam</returns>
  bool FindOrCreate(string name, SteamLeaderboardSort sort, SteamLeaderboardDisplay display = SteamLeaderboardDisplay.Number);

  /// <summary>
  /// Uploads a score of the player, answered by <see cref="Events.SteamScoreUploadedEvent"/>. Steam limits how often a game can
  /// do this, so upload final scores and not every change
  /// </summary>
  /// <param name="leaderboard">The leaderboard</param>
  /// <param name="score">The score</param>
  /// <param name="keepBest">Keep the player's old score when that is better, false always replaces it</param>
  /// <returns>Will return false without Steam</returns>
  bool Upload(SteamLeaderboard leaderboard, int score, bool keepBest = true);

  /// <summary>
  /// Downloads entries by rank, answered by <see cref="Events.SteamLeaderboardEntriesEvent"/>
  /// </summary>
  /// <param name="leaderboard">The leaderboard</param>
  /// <param name="count">How many entries</param>
  /// <param name="firstRank">The rank to start at, 1 is the top</param>
  /// <returns>Will return false without Steam</returns>
  bool DownloadTop(SteamLeaderboard leaderboard, int count = 10, int firstRank = 1);

  /// <summary>
  /// Downloads the entries around the player's own, answered by <see cref="Events.SteamLeaderboardEntriesEvent"/>
  /// </summary>
  /// <param name="leaderboard">The leaderboard</param>
  /// <param name="above">How many better entries</param>
  /// <param name="below">How many worse entries</param>
  /// <returns>Will return false without Steam</returns>
  bool DownloadAroundPlayer(SteamLeaderboard leaderboard, int above = 5, int below = 5);

  /// <summary>
  /// Downloads the entries of the player and their friends, answered by <see cref="Events.SteamLeaderboardEntriesEvent"/>
  /// </summary>
  /// <param name="leaderboard">The leaderboard</param>
  /// <returns>Will return false without Steam</returns>
  bool DownloadFriends(SteamLeaderboard leaderboard);
}
