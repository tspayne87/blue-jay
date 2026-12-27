using BlueJay.Networking.Steam.Services;
using Steamworks;
using SteamFriends = Steamworks.SteamFriends;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// Steam's friends and overlay through Facepunch.Steamworks
/// </summary>
internal sealed class FacepunchSteamFriendsApi : ISteamFriendsApi
{
  /// <inheritdoc />
  public bool IsOverlayAvailable => SteamUtils.IsOverlayOpened;

  /// <inheritdoc />
  public IReadOnlyList<SteamFriend> GetFriends() => SteamFriends.GetFriends().Select(Read).ToArray();

  /// <inheritdoc />
  public SteamFriend GetUser(SteamUserId userId) => Read(new Friend(userId.Value));

  /// <inheritdoc />
  public async Task<SteamAvatarImage?> GetAvatarAsync(SteamUserId userId, SteamAvatarSize size)
  {
    var image = await (size switch
    {
      SteamAvatarSize.Small => SteamFriends.GetSmallAvatarAsync(userId.Value),
      SteamAvatarSize.Medium => SteamFriends.GetMediumAvatarAsync(userId.Value),
      SteamAvatarSize.Large => SteamFriends.GetLargeAvatarAsync(userId.Value),
      _ => throw new ArgumentOutOfRangeException(nameof(size), size, null)
    }).ConfigureAwait(false);

    return image is { } x ? new SteamAvatarImage((int)x.Width, (int)x.Height, x.Data) : null;
  }

  /// <inheritdoc />
  public bool SetRichPresence(string key, string value) => SteamFriends.SetRichPresence(key, value);

  /// <inheritdoc />
  public void ClearRichPresence() => SteamFriends.ClearRichPresence();

  /// <inheritdoc />
  public void OpenOverlay(SteamOverlayPage page) => SteamFriends.OpenOverlay(page.ToString().ToLowerInvariant());

  /// <inheritdoc />
  public void OpenOverlay(SteamUserId userId, SteamUserPage page) => SteamFriends.OpenUserOverlay(userId.Value, page switch
  {
    SteamUserPage.Profile => "steamid",
    SteamUserPage.Chat => "chat",
    SteamUserPage.Stats => "stats",
    SteamUserPage.Achievements => "achievements",
    SteamUserPage.AddFriend => "friendadd",
    _ => throw new ArgumentOutOfRangeException(nameof(page), page, null)
  });

  /// <inheritdoc />
  public void OpenStore(uint appId) => SteamFriends.OpenStoreOverlay(appId);

  /// <inheritdoc />
  public void OpenWebPage(string url) => SteamFriends.OpenWebOverlay(url);

  /// <summary>
  /// Reads everything kept about a user
  /// </summary>
  /// <param name="friend">The user</param>
  /// <returns>Will return the user as they are now</returns>
  internal static SteamFriend Read(Friend friend) => new SteamFriend(
    new SteamUserId(friend.Id),
    friend.Name,
    friend.State switch
    {
      FriendState.Online => SteamFriendStatus.Online,
      FriendState.Busy => SteamFriendStatus.Busy,
      FriendState.Away => SteamFriendStatus.Away,
      FriendState.Snooze => SteamFriendStatus.Snooze,
      FriendState.LookingToTrade => SteamFriendStatus.LookingToTrade,
      FriendState.LookingToPlay => SteamFriendStatus.LookingToPlay,
      _ => SteamFriendStatus.Offline
    },
    friend.IsFriend,
    friend.IsPlayingThisGame);
}
