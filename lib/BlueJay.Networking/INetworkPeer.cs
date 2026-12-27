namespace BlueJay.Networking;

/// <summary>
/// This player's side of the network, shared by every view. One player hosts and the others connect to them. Messages are not sent
/// here but by dispatching a <see cref="NetworkMessage{T}"/>. Use it from the game thread only
/// </summary>
/// <remarks>
/// Without a session the local player is the only player and the host, and messages are just handled locally. So a game for one player
/// needs no code of its own. Problems with the network never throw: a call that cannot start returns false, and everything after that
/// is told through events.
/// </remarks>
public interface INetworkPeer
{
  /// <summary>
  /// What it is doing
  /// </summary>
  NetworkState State { get; }

  /// <summary>
  /// If this player decides what happens, also true without a session. It can change when the host leaves, so check it when it is needed instead of remembering it
  /// </summary>
  bool IsHost { get; }

  /// <summary>
  /// Everyone in the session, only the local player without one
  /// </summary>
  IReadOnlyList<NetworkPlayer> Players { get; }

  /// <summary>
  /// The player on this computer. Another object for each session
  /// </summary>
  NetworkPlayer LocalPlayer { get; }

  /// <summary>
  /// The player hosting the session, the local player without one
  /// </summary>
  NetworkPlayer HostPlayer { get; }

  /// <summary>
  /// What others need to join this session, null when offline or still starting. Changes with the host
  /// </summary>
  NetworkAddress? Address { get; }

  /// <summary>
  /// The local player's name. In a session a change is used from the next one on
  /// </summary>
  string PlayerName { get; set; }

  /// <summary>
  /// If others can join, true unless changed. Only the host can change it, and it is true again for the next session
  /// </summary>
  bool IsJoinable { get; }

  /// <summary>
  /// If what comes in is handled, true unless changed. While false everything waits in order: messages, players joining and leaving,
  /// and on the host also what clients send each other. It can be turned off in the middle of a frame. Turn it off before switching to
  /// another view and on in that view's Enter, so nothing goes to the old view
  /// </summary>
  /// <remarks>
  /// Keep it off for a few seconds at most, as someone who is joining gives up after 10, and a new host waits 10 for
  /// everyone
  /// </remarks>
  bool IsReceiving { get; set; }

  /// <summary>
  /// Starts a session. Answered by <see cref="Events.PeerStartedEvent"/> or <see cref="Events.PeerFailedEvent"/>
  /// </summary>
  /// <param name="options">How to host</param>
  /// <returns>Will return false, sending no event, if there already is a session or no connector is available</returns>
  bool Host(HostOptions options);

  /// <summary>
  /// Joins a session. Answered by <see cref="Events.PeerStartedEvent"/> or <see cref="Events.PeerFailedEvent"/>. Messages
  /// dispatched before that are not sent or handled, but reported as a <see cref="Events.NetworkErrorEvent"/>
  /// </summary>
  /// <param name="address">Where the session is</param>
  /// <returns>Will return false, sending no event, if there already is a session, the connector is missing or not available, or it
  /// does not understand the address</returns>
  bool Join(NetworkAddress address);

  /// <summary>
  /// Leaves the session, or stops starting or joining one. When the host leaves another player takes
  /// over, see <see cref="HostOptions.KeepWhenHostLeaves"/>
  /// </summary>
  /// <remarks>
  /// Takes effect at once: what is still waiting is dropped and only <see cref="Events.PeerEndedEvent"/> follows. Reliable messages
  /// already sent still get about a second to arrive, unless the next session is started before that
  /// </remarks>
  void Leave();

  /// <summary>
  /// Says if the local player is ready, which everyone sees in <see cref="NetworkPlayer.IsReady"/>. False again for the next session
  /// </summary>
  /// <param name="ready">If the player is ready</param>
  /// <returns>Will return false while a session is starting or being joined</returns>
  bool SetReady(bool ready);

  /// <summary>
  /// Removes a player from the session. Messages sent to them before still arrive
  /// </summary>
  /// <param name="player">The player to remove</param>
  /// <returns>Will return false if this is not the host, or the player is the host or not in the session</returns>
  bool Kick(NetworkPlayer player);

  /// <summary>
  /// Lets others join or not, for example once a match has started. Players already in the session stay
  /// </summary>
  /// <param name="joinable">If others can join</param>
  /// <returns>Will return false if this is not hosting a session</returns>
  bool SetJoinable(bool joinable);

  /// <summary>
  /// How long a message takes to a player and back, in milliseconds. A client only knows this for the host
  /// </summary>
  /// <param name="player">The player</param>
  /// <returns>Will return null when it is not known</returns>
  int? GetPing(NetworkPlayer player);
}
