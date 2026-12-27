namespace BlueJay.Networking;

/// <summary>
/// Why a session or a player's part in it ended, or why it could not start. The numbers are sent to other computers, so keep them
/// </summary>
public enum SessionReason : byte
{
  /// <summary>
  /// Something went wrong that has no reason of its own
  /// </summary>
  Error = 0,

  /// <summary>
  /// The player left
  /// </summary>
  Left = 1,

  /// <summary>
  /// The host removed the player
  /// </summary>
  Kicked = 2,

  /// <summary>
  /// The host left, and nobody took over or they could not be reached
  /// </summary>
  HostLeft = 3,

  /// <summary>
  /// There is no room for another player
  /// </summary>
  Full = 4,

  /// <summary>
  /// The host does not let anyone join right now
  /// </summary>
  NotJoinable = 5,

  /// <summary>
  /// The host runs another game
  /// </summary>
  WrongGame = 6,

  /// <summary>
  /// The host runs another version of the game, or of this library
  /// </summary>
  WrongVersion = 7,

  /// <summary>
  /// The player may not join this session
  /// </summary>
  NotAllowed = 8,

  /// <summary>
  /// There is no session at the address
  /// </summary>
  NotFound = 9,

  /// <summary>
  /// The other side stopped answering
  /// </summary>
  TimedOut = 10,

  /// <summary>
  /// The connector stopped working, for example because Steam was closed
  /// </summary>
  Unavailable = 11
}
