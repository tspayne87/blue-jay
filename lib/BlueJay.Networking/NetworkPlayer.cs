namespace BlueJay.Networking;

/// <summary>
/// A player in a session. The same player is the same object for as long as they are in the session
/// </summary>
public sealed class NetworkPlayer
{
  /// <summary>
  /// Identifies the player in this session, the same on every computer. Not used again for a while after a player leaves
  /// </summary>
  public int Id { get; }

  /// <summary>
  /// The name the player gave, on one line and never empty. Players can pick any name, also one that is taken or has characters the
  /// game's font is missing, which MonoGame throws on unless the font has a default character
  /// </summary>
  public string Name { get; internal set; }

  /// <summary>
  /// If the player said they are ready, see <see cref="INetworkPeer.SetReady"/>. What it is used for is up to the game
  /// </summary>
  public bool IsReady { get; internal set; }

  /// <summary>
  /// If this player hosts the session. It can change, so check it when it is needed instead of remembering it
  /// </summary>
  public bool IsHost { get; internal set; }

  /// <summary>
  /// If this is the player on this computer
  /// </summary>
  public bool IsLocal { get; }

  /// <summary>
  /// The connection that reaches the player, on the host only. 0 when there is none
  /// </summary>
  internal int Connection { get; set; }

  /// <summary>
  /// Creates a player
  /// </summary>
  /// <param name="id">The id the host gave</param>
  /// <param name="name">The name, already checked</param>
  /// <param name="isHost">If this player hosts the session</param>
  /// <param name="isLocal">If this is the player on this computer</param>
  internal NetworkPlayer(int id, string name, bool isHost, bool isLocal)
  {
    Id = id;
    Name = name;
    IsHost = isHost;
    IsLocal = isLocal;
  }

  /// <inheritdoc />
  public override string ToString() => $"{Name} ({Id})";
}
