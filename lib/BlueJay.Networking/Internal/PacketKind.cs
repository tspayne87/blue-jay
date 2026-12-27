namespace BlueJay.Networking.Internal;

/// <summary>
/// The first byte of everything that is sent. Hello, its beginning and Goodbye have to stay the same in every version, so different
/// versions can still tell each other apart. The highest bit is <see cref="Unreliable"/>
/// </summary>
/// <remarks>
/// A message is the id of its type followed by what the type wrote
/// </remarks>
internal enum PacketKind : byte
{
  /// <summary>
  /// Client to host, first of all: marker, protocol version, game id, game version, player name
  /// </summary>
  Hello = 1,

  /// <summary>
  /// Either way: this side is done, with the reason. The other side answers by closing the connection
  /// </summary>
  Goodbye = 2,

  /// <summary>
  /// Host to client, the client is in: its id, the host's id, how many players there are, then the id, ready state and name of each
  /// </summary>
  Welcome = 3,

  /// <summary>
  /// Host to client: id and name of a new player
  /// </summary>
  PlayerJoined = 4,

  /// <summary>
  /// Host to client: id of a player who left, and the reason
  /// </summary>
  PlayerLeft = 5,

  /// <summary>
  /// Client to host: if the client is ready
  /// </summary>
  Ready = 6,

  /// <summary>
  /// Host to client: id of a player, and if they are ready
  /// </summary>
  PlayerReady = 7,

  /// <summary>
  /// Client to host: a message for the host
  /// </summary>
  ToHost = 8,

  /// <summary>
  /// Client to host: a message for the host and to pass on to every other client
  /// </summary>
  ToEveryone = 9,

  /// <summary>
  /// Client to host: a message to pass on, after the id of who it is for
  /// </summary>
  ToPlayer = 10,

  /// <summary>
  /// Host to client: a message, after the id of who sent it
  /// </summary>
  Message = 11,

  /// <summary>
  /// Added to the kinds that carry a message when it was sent unreliably
  /// </summary>
  Unreliable = 0x80
}
