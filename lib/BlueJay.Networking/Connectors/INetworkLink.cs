namespace BlueJay.Networking.Connectors;

/// <summary>
/// The connections of one session: every client for a host, only the host for a client. A client can become the host. Called from the game thread only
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

  /// <summary>
  /// Host only: where the player behind a connection could be reached by the others if it was the host
  /// </summary>
  /// <param name="connection">The connection</param>
  /// <returns>Will return the address for <see cref="MoveTo"/>, or null when that player cannot be a host</returns>
  string? GetAddress(int connection);

  /// <summary>
  /// Host only: who is behind a connection, as far as they cannot choose it themselves, such as an IP address. Connections from the same
  /// computer give the same. Used to keep one of them from taking the place of everyone else who wants to join
  /// </summary>
  /// <param name="connection">The connection</param>
  /// <returns>Will return the source, empty when the connection is gone</returns>
  string GetSource(int connection);

  /// <summary>
  /// Host only: this host is about to leave, and says who takes over. For what a connector has to give them while both are still there.
  /// Called again when it becomes someone else
  /// </summary>
  /// <param name="connection">The connection of the next host</param>
  void HandOver(int connection);

  /// <summary>
  /// Client only: connects to another host, after the connection to the last one is gone. Keeps trying, because that host may not know
  /// yet that it is one. Answers with <see cref="INetworkLinkEvents.Connected"/>, and never gives up by itself. Called again when that
  /// connection is lost too early
  /// </summary>
  /// <param name="address">An address from <see cref="GetAddress"/>, as the old host saw it. It comes from another computer, so leave out
  /// what makes no sense to connect to</param>
  /// <returns>Will return the address others need to join the session at that host, which can be the one it already had</returns>
  string MoveTo(string address);

  /// <summary>
  /// Client only: becomes the host, after the connection to the last one is gone. Until this is called others must not be able to
  /// connect. Answers with <see cref="INetworkLinkEvents.Started"/> or <see cref="INetworkLinkEvents.Failed"/>
  /// </summary>
  /// <remarks>
  /// Players who were in the session have to be able to connect even after <see cref="SetJoinable"/> with false
  /// </remarks>
  /// <param name="options">How the last host did it, except for <see cref="HostOptions.Connector"/></param>
  void TakeOver(HostOptions options);
}
