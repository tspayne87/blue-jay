namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// A user's place on a leaderboard
/// </summary>
/// <param name="Rank">The place among everyone, 1 is the top</param>
/// <param name="UserId">The user</param>
/// <param name="UserName">The user's display name</param>
/// <param name="Score">The user's score</param>
public sealed record SteamLeaderboardEntry(int Rank, SteamUserId UserId, string UserName, int Score);
