namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// An achievement as it was when it was read, it does not change afterwards
/// </summary>
/// <param name="Name">The API name set on the Steamworks site, used to unlock it</param>
/// <param name="DisplayName">The name shown to the player, in the language picked for the game</param>
/// <param name="Description">The description shown to the player, empty for hidden achievements</param>
/// <param name="IsUnlocked">If the player has it</param>
/// <param name="UnlockedAt">When the player got it in UTC, null when locked or not known</param>
public sealed record SteamAchievement(string Name, string DisplayName, string Description, bool IsUnlocked, DateTime? UnlockedAt);
