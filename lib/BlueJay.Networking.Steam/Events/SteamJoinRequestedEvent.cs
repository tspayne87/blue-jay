namespace BlueJay.Networking.Steam.Events;

/// <summary>
/// Sent when the player picks "Join game" on a friend while the game runs. Friends can be joined when their game has set the
/// "connect" rich presence key. When the game is not running yet, Steam starts it with that value on the command line instead
/// </summary>
/// <param name="friendId">The friend to join</param>
/// <param name="connect">The friend's "connect" value</param>
public sealed class SteamJoinRequestedEvent(SteamUserId friendId, string connect)
{
  /// <summary>
  /// The friend to join
  /// </summary>
  public SteamUserId FriendId { get; } = friendId;

  /// <summary>
  /// The friend's "connect" value. It comes from another player's computer, so check it before using it
  /// </summary>
  public string Connect { get; } = connect;
}
