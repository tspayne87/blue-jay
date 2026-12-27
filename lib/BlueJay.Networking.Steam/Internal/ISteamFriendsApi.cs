using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// Steam's friends and overlay, only to be used while Steam is available. Facepunch's class is static, this lets tests replace
/// it. The members do what their namesakes on <see cref="ISteamFriends"/> do
/// </summary>
internal interface ISteamFriendsApi
{
  /// <inheritdoc cref="ISteamFriends.IsOverlayAvailable" />
  bool IsOverlayAvailable { get; }

  /// <inheritdoc cref="ISteamFriends.GetFriends" />
  IReadOnlyList<SteamFriend> GetFriends();

  /// <summary>
  /// Reads any user
  /// </summary>
  SteamFriend GetUser(SteamUserId userId);

  /// <summary>
  /// Loads an avatar, can finish on any thread
  /// </summary>
  /// <returns>Will return the avatar, null if the user has none</returns>
  Task<SteamAvatarImage?> GetAvatarAsync(SteamUserId userId, SteamAvatarSize size);

  /// <inheritdoc cref="ISteamFriends.SetRichPresence" />
  bool SetRichPresence(string key, string value);

  /// <summary>
  /// Removes all rich presence
  /// </summary>
  void ClearRichPresence();

  /// <summary>
  /// Opens the overlay
  /// </summary>
  void OpenOverlay(SteamOverlayPage page);

  /// <summary>
  /// Opens the overlay on a page about another user
  /// </summary>
  void OpenOverlay(SteamUserId userId, SteamUserPage page);

  /// <summary>
  /// Opens the overlay on a store page
  /// </summary>
  void OpenStore(uint appId);

  /// <summary>
  /// Opens the overlay's web browser
  /// </summary>
  void OpenWebPage(string url);
}
