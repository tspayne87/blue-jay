using BlueJay.Core.Container;

namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// The player's friends, their avatars, what friends see about the player, and the Steam overlay
/// </summary>
/// <remarks>
/// Each view has its own, which keeps the avatars the view asked for and disposes them with it. Without Steam every read is
/// empty and everything else returns false.
/// </remarks>
public interface ISteamFriends
{
  /// <summary>
  /// If the overlay can be opened. It is false for about the first second after starting, and stays false when the
  /// player turned the overlay off or it could not attach to the game
  /// </summary>
  bool IsOverlayAvailable { get; }

  /// <summary>
  /// Reads the player's friends, in no particular order
  /// </summary>
  /// <returns>Will return the friends, empty without Steam</returns>
  IReadOnlyList<SteamFriend> GetFriends();

  /// <summary>
  /// Reads any user. Steam may not know the name of users who are not friends, it sends
  /// <see cref="Events.SteamFriendChangedEvent"/> when it finds out
  /// </summary>
  /// <param name="userId">The user to read</param>
  /// <returns>Will return the user, null without Steam or a valid id</returns>
  SteamFriend? GetUser(SteamUserId userId);

  /// <summary>
  /// Gets an avatar this view has already loaded
  /// </summary>
  /// <param name="userId">The user the avatar is of</param>
  /// <param name="size">The size of the avatar</param>
  /// <returns>Will return the avatar, null if it was not loaded</returns>
  ITexture2DContainer? GetAvatar(SteamUserId userId, SteamAvatarSize size = SteamAvatarSize.Medium);

  /// <summary>
  /// Loads an avatar, answered by <see cref="Events.SteamAvatarLoadedEvent"/>. Asking again while it loads does not load it
  /// twice, and one that was loaded before is answered in the next frame
  /// </summary>
  /// <param name="userId">The user the avatar is of</param>
  /// <param name="size">The size of the avatar</param>
  /// <returns>Will return false, with no answer to follow, without Steam or a valid id</returns>
  bool RequestAvatar(SteamUserId userId, SteamAvatarSize size = SteamAvatarSize.Medium);

  /// <summary>
  /// Changes what friends see about what the player is doing. "steam_display" picks a text set up on the Steamworks site,
  /// "connect" lets friends join, see <see cref="Events.SteamJoinRequestedEvent"/>
  /// </summary>
  /// <param name="key">The rich presence key</param>
  /// <param name="value">The value, empty removes the key</param>
  /// <returns>Will return false if Steam refused, such as for a value that is too long</returns>
  bool SetRichPresence(string key, string value);

  /// <summary>
  /// Removes everything set by <see cref="SetRichPresence"/>
  /// </summary>
  /// <returns>Will return false without Steam</returns>
  bool ClearRichPresence();

  /// <summary>
  /// Opens the overlay. <see cref="Events.SteamOverlayEvent"/> follows when it shows
  /// </summary>
  /// <param name="page">The page to open</param>
  /// <returns>Will return false if the overlay is not available</returns>
  bool OpenOverlay(SteamOverlayPage page);

  /// <summary>
  /// Opens the overlay on a page about another user
  /// </summary>
  /// <param name="userId">The user</param>
  /// <param name="page">The page to open</param>
  /// <returns>Will return false if the overlay is not available or the id is not valid</returns>
  bool OpenOverlay(SteamUserId userId, SteamUserPage page);

  /// <summary>
  /// Opens the overlay on a store page
  /// </summary>
  /// <param name="appId">The app id of the game or DLC to show</param>
  /// <returns>Will return false if the overlay is not available</returns>
  bool OpenStore(uint appId);

  /// <summary>
  /// Opens the overlay's web browser
  /// </summary>
  /// <param name="url">The full address, with http:// or https://</param>
  /// <returns>Will return false if the overlay is not available</returns>
  bool OpenWebPage(string url);
}
