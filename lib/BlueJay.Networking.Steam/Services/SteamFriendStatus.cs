namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// What a user is up to, as shown in the friends list
/// </summary>
public enum SteamFriendStatus
{
  /// <summary>
  /// Not signed in, or hiding it
  /// </summary>
  Offline,

  /// <summary>
  /// Signed in
  /// </summary>
  Online,

  /// <summary>
  /// Does not want to be disturbed
  /// </summary>
  Busy,

  /// <summary>
  /// Has been away for a while
  /// </summary>
  Away,

  /// <summary>
  /// Has been away for a long time
  /// </summary>
  Snooze,

  /// <summary>
  /// Wants to trade
  /// </summary>
  LookingToTrade,

  /// <summary>
  /// Wants to play
  /// </summary>
  LookingToPlay
}
