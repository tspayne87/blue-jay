namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// A Steam user as they were when they were read, it does not change afterwards
/// </summary>
/// <param name="Id">The user's id</param>
/// <param name="Name">The user's display name</param>
/// <param name="Status">What the user is up to</param>
/// <param name="IsFriend">If the user is a friend of the player</param>
/// <param name="IsPlayingThisGame">If the user is in this game right now</param>
public sealed record SteamFriend(SteamUserId Id, string Name, SteamFriendStatus Status, bool IsFriend, bool IsPlayingThisGame);
