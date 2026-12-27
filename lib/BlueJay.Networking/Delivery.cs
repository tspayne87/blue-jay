namespace BlueJay.Networking;

/// <summary>
/// How a message travels
/// </summary>
public enum Delivery
{
  /// <summary>
  /// Arrives, in the order it was sent
  /// </summary>
  Reliable,

  /// <summary>
  /// May be lost, arrive out of order or arrive twice. For things sent many times a second, such as positions
  /// </summary>
  Unreliable
}
