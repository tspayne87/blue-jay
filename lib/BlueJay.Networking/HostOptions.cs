namespace BlueJay.Networking;

/// <summary>
/// How to host a session
/// </summary>
public sealed class HostOptions
{
  /// <summary>
  /// The name others see when searching for sessions
  /// </summary>
  public string Name { get; init; } = string.Empty;

  /// <summary>
  /// The most players, with the host, up to <see cref="NetworkLimits.MaxPlayers"/>
  /// </summary>
  public int MaxPlayers { get; init; } = 4;

  /// <summary>
  /// If another player becomes the host when this one leaves or loses the connection, true by default. Turn it off when only the host
  /// knows something the game needs, such as a hidden deck. The session then ends with the host
  /// </summary>
  /// <remarks>
  /// The other players get to know where the next host can be reached, which can be an IP address
  /// </remarks>
  public bool KeepWhenHostLeaves { get; init; } = true;

  /// <summary>
  /// Who can find the session, friends by default. Direct connections ignore it, as they are never shown to anyone
  /// </summary>
  public SessionVisibility Visibility { get; init; }

  /// <summary>
  /// The connector to use, by <see cref="Connectors.INetworkConnector.Name"/>. When null the first available one is used, in the
  /// order they were registered
  /// </summary>
  public string? Connector { get; init; }
}
