namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// What happens to connections. Called on the game thread, while Steam's callbacks run or during <see cref="ISteamSocketsApi.Receive"/>
/// </summary>
internal interface ISteamSocketEvents
{
  /// <summary>
  /// Someone wants to connect to <see cref="ISteamSocketsApi.Listen"/>, and waits until that is accepted or closed
  /// </summary>
  /// <param name="connection">The connection</param>
  /// <param name="user">Who it is, Steam makes sure of that</param>
  void OnConnecting(uint connection, ulong user);

  /// <summary>
  /// A connection works, in either direction
  /// </summary>
  void OnConnected(uint connection);

  /// <summary>
  /// A connection ended or was never made. Can also be about one that was closed here. What it brought before can still be read, until
  /// it is closed here
  /// </summary>
  /// <param name="connection">The connection</param>
  /// <param name="byOther">If the other side closed it, otherwise there was a problem</param>
  /// <param name="reason">The number the other side gave</param>
  void OnEnded(uint connection, bool byOther, int reason);

  /// <summary>
  /// A message was read
  /// </summary>
  void OnReceived(uint connection, ReadOnlySpan<byte> data);
}

/// <summary>
/// Steam's connections between players, only to be used while Steam is available. Facepunch's classes are static, this lets tests
/// replace them. Every connection has to be closed, also after it ended
/// </summary>
internal interface ISteamSocketsApi
{
  /// <summary>
  /// Lets Steam find its relays in advance, as that takes a moment
  /// </summary>
  void Prepare();

  /// <summary>
  /// Lets others connect to this player
  /// </summary>
  /// <returns>Will return what to dispose to stop, which also drops connections that were not closed before. Null if it does not work</returns>
  IDisposable? Listen(ISteamSocketEvents events);

  /// <summary>
  /// Starts connecting to a player
  /// </summary>
  /// <returns>Will return the connection, 0 if it is clear right away that it does not work</returns>
  uint Connect(ulong user, ISteamSocketEvents events);

  /// <summary>
  /// Lets someone in who is connecting
  /// </summary>
  /// <returns>Will return false if they are already gone</returns>
  bool Accept(uint connection);

  /// <summary>
  /// Ends a connection and forgets it
  /// </summary>
  /// <param name="connection">The connection</param>
  /// <param name="reason">A number for the other side</param>
  void Close(uint connection, int reason);

  /// <summary>
  /// Sends a message
  /// </summary>
  /// <returns>Will return false if it was not sent</returns>
  bool Send(uint connection, ReadOnlySpan<byte> data, Delivery delivery);

  /// <summary>
  /// Reads the next message, which is given to <see cref="ISteamSocketEvents.OnReceived"/>. Those not read stay with Steam
  /// </summary>
  /// <returns>Will return false if there is none</returns>
  bool Receive(uint connection);

  /// <summary>
  /// The milliseconds to the other side and back, null if not known
  /// </summary>
  int? GetPing(uint connection);
}
