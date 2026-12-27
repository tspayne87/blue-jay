namespace BlueJay.Networking;

/// <summary>
/// The largest messages that can be sent, the same for every connector
/// </summary>
public static class NetworkLimits
{
  /// <summary>
  /// The most bytes the session adds in front of a message
  /// </summary>
  public const int HeaderSize = 16;

  /// <summary>
  /// The most bytes in a reliable message. With the header it is 512 KB, the most Steam takes
  /// </summary>
  public const int MaxReliableSize = 512 * 1024 - HeaderSize;

  /// <summary>
  /// The most bytes in an unreliable message, small enough to never be split up
  /// </summary>
  public const int MaxUnreliableSize = 1024;

  /// <summary>
  /// The most players in a session, with the host
  /// </summary>
  public const int MaxPlayers = 256;

  /// <summary>
  /// The most characters in a player's name, longer ones are cut off
  /// </summary>
  public const int MaxNameLength = 32;
}
