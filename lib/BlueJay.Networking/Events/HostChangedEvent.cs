namespace BlueJay.Networking.Events;

/// <summary>
/// Sent when another player became the host, after the <see cref="PlayerLeftEvent"/> of the old one. The new host has to decide what the
/// old one decided from now on, so it should send everyone the current state of the game
/// </summary>
/// <remarks>
/// When the old host left normally nothing got lost. When it vanished, the last messages may have reached only some of the players
/// </remarks>
/// <param name="oldHost">Who was the host</param>
/// <param name="newHost">Who is the host, can be the local player</param>
public sealed class HostChangedEvent(NetworkPlayer oldHost, NetworkPlayer newHost)
{
  /// <summary>
  /// Who was the host
  /// </summary>
  public NetworkPlayer OldHost { get; } = oldHost;

  /// <summary>
  /// Who is the host, can be the local player
  /// </summary>
  public NetworkPlayer NewHost { get; } = newHost;
}
