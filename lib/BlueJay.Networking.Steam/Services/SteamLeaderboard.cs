namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// A leaderboard found by <see cref="ISteamLeaderboards"/>. It is the target of the events about it, so a listener can follow
/// one leaderboard: <c>AddEventListener&lt;SteamLeaderboardEntriesEvent&gt;(callback, leaderboard)</c>
/// </summary>
/// <param name="name">The name set on the Steamworks site</param>
public sealed class SteamLeaderboard(string name)
{
  /// <summary>
  /// The name set on the Steamworks site
  /// </summary>
  public string Name { get; } = name;

  /// <summary>
  /// What Steam knows the leaderboard by, null for one that did not come from Steam
  /// </summary>
  internal object? Handle { get; init; }
}
