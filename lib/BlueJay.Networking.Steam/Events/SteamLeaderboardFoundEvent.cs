using System.Diagnostics.CodeAnalysis;
using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Events;

/// <summary>
/// Sent when looking for a leaderboard ended, see <see cref="ISteamLeaderboards.Find"/>
/// </summary>
/// <param name="name">The name that was looked for</param>
/// <param name="leaderboard">The leaderboard, null when there is none or Steam could not be reached</param>
public sealed class SteamLeaderboardFoundEvent(string name, SteamLeaderboard? leaderboard)
{
  /// <summary>
  /// If the leaderboard was found
  /// </summary>
  [MemberNotNullWhen(true, nameof(Leaderboard))]
  public bool Success => Leaderboard != null;

  /// <summary>
  /// The name that was looked for
  /// </summary>
  public string Name { get; } = name;

  /// <summary>
  /// The leaderboard, null when there is none or Steam could not be reached
  /// </summary>
  public SteamLeaderboard? Leaderboard { get; } = leaderboard;
}
