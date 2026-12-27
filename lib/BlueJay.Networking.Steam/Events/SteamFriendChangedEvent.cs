using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Events;

/// <summary>
/// Sent when something about a user changed, such as their name, status or game. Steam sends many of these after starting, and
/// also for the player and for users who are not friends, see <see cref="SteamFriend.IsFriend"/>
/// </summary>
/// <param name="friend">The user as they are now</param>
public sealed class SteamFriendChangedEvent(SteamFriend friend)
{
  /// <summary>
  /// The user as they are now
  /// </summary>
  public SteamFriend Friend { get; } = friend;
}
