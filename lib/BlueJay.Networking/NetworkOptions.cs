namespace BlueJay.Networking;

/// <summary>
/// The game's settings for <see cref="INetworkPeer"/>
/// </summary>
public sealed class NetworkOptions
{
  /// <summary>
  /// Tells games apart, players can only join a host with the same one
  /// </summary>
  public required string GameId { get; init; }

  /// <summary>
  /// The version of the game, players can only join a host with the same one. Change it whenever the game's messages change
  /// </summary>
  public string GameVersion { get; init; } = string.Empty;

  /// <summary>
  /// How many bytes from one player may wait to be handled, 8 MB by default. Past that unreliable messages are dropped, and a
  /// reliable one ends the player's connection. It has to hold what arrives while the game loads or
  /// <see cref="INetworkPeer.IsReceiving"/> is off
  /// </summary>
  public int MaxWaitingBytes { get; init; } = 8 * 1024 * 1024;
}
