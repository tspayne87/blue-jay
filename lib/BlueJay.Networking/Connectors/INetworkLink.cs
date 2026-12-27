namespace BlueJay.Networking.Connectors;

/// <summary>
/// The connections of one session: every client for a host, only the host for a client. Called from the game thread only
/// </summary>
/// <remarks>
/// Disposing it closes every connection right away, telling the other sides when possible, and stops all work.
/// </remarks>
public interface INetworkLink : IDisposable
{
  /// <summary>
  /// Called every frame, before what was reported is handled. For connectors that have to work on the game thread
  /// </summary>
  void Update();

  /// <summary>
  /// Sends bytes over a connection
  /// </summary>
  /// <param name="connection">The connection</param>
  /// <param name="data">The bytes, up to <see cref="NetworkLimits.HeaderSize"/> more than the limits for messages. Copy them, they
  /// change once this returns</param>
  /// <param name="delivery">How they travel</param>
  /// <returns>Will return false if they were not sent: the connection is gone, or too much is waiting to be sent</returns>
  bool Send(int connection, ReadOnlySpan<byte> data, Delivery delivery);

  /// <summary>
  /// Closes a connection right away, telling the other side why. Not reported back through
  /// <see cref="INetworkLinkEvents.Disconnected"/>. Does nothing if the connection is already gone
  /// </summary>
  /// <param name="connection">The connection</param>
  /// <param name="reason">Why, the other side reports this to its session</param>
  void Disconnect(int connection, SessionReason reason);

  /// <summary>
  /// The host lets others join or not. The session already refuses them, this is for showing it in searches
  /// </summary>
  /// <param name="joinable">If others can join</param>
  void SetJoinable(bool joinable);

  /// <summary>
  /// How long a message takes to the other side and back, in milliseconds
  /// </summary>
  /// <param name="connection">The connection</param>
  /// <returns>Will return null when it is not known</returns>
  int? GetPing(int connection);
}
