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
  /// The connector to use, by <see cref="Connectors.INetworkConnector.Name"/>. When null the first available one is used, in the
  /// order they were registered
  /// </summary>
  public string? Connector { get; init; }
}
