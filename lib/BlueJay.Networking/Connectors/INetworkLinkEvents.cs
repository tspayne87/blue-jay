namespace BlueJay.Networking.Connectors;

/// <summary>
/// What a link reports to the session. Safe to call from any thread, and never waits
/// </summary>
/// <remarks>
/// The calls about one connection must not overlap, and have to be in order: connected, received, and disconnected last, after
/// everything the other side sent before it closed. Connections are numbers above 0 that are used once per link.
/// </remarks>
public interface INetworkLinkEvents
{
  /// <summary>
  /// The host accepts connections
  /// </summary>
  /// <param name="address">What others need to join, without the connector's name</param>
  void Started(string address);

  /// <summary>
  /// The link could not start or connect, or stopped working as a whole. Nothing may be reported after it
  /// </summary>
  /// <param name="reason">Why</param>
  void Failed(SessionReason reason);

  /// <summary>
  /// A connection is ready to send and receive
  /// </summary>
  /// <param name="connection">The connection</param>
  void Connected(int connection);

  /// <summary>
  /// Bytes arrived
  /// </summary>
  /// <param name="connection">The connection they came from</param>
  /// <param name="data">The bytes, they are copied</param>
  void Received(int connection, ReadOnlySpan<byte> data);

  /// <summary>
  /// If there is room for more bytes from a connection. A connector that can leave them waiting on the network should check this
  /// before reading, as a reliable message without room ends the connection
  /// </summary>
  /// <param name="connection">The connection</param>
  /// <returns>Will return true if there is room</returns>
  bool HasRoom(int connection);

  /// <summary>
  /// The other side closed the connection, or it was lost
  /// </summary>
  /// <param name="connection">The connection</param>
  /// <param name="reason">The reason the other side gave, or <see cref="SessionReason.TimedOut"/> when it stopped answering</param>
  void Disconnected(int connection, SessionReason reason);

  /// <summary>
  /// Something threw where nobody could catch it. Becomes a <see cref="Events.NetworkErrorEvent"/>
  /// </summary>
  /// <param name="exception">What was thrown</param>
  void Error(Exception exception);
}
