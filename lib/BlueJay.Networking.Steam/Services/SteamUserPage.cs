namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// The pages of the Steam overlay about another user
/// </summary>
public enum SteamUserPage
{
  /// <summary>
  /// The user's profile
  /// </summary>
  Profile,

  /// <summary>
  /// A chat with the user
  /// </summary>
  Chat,

  /// <summary>
  /// The user's stats for the game
  /// </summary>
  Stats,

  /// <summary>
  /// The user's achievements for the game
  /// </summary>
  Achievements,

  /// <summary>
  /// Asks the player to add the user as a friend
  /// </summary>
  AddFriend
}
