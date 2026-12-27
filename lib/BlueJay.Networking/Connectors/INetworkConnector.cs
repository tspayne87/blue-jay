namespace BlueJay.Networking.Connectors;

/// <summary>
/// One way to reach other players, such as Steam. Register it as a singleton <see cref="INetworkConnector"/>. Games use
/// <see cref="INetworkPeer"/>, this is only for writing a connector
/// </summary>
/// <remarks>
/// A connector only moves bytes. Players, joining and saying goodbye are handled by the session. Network problems must not throw,
/// report them to the <see cref="INetworkLinkEvents"/>.
/// </remarks>
public interface INetworkConnector
{
  /// <summary>
  /// The name used in <see cref="NetworkAddress"/>, without a colon
  /// </summary>
  string Name { get; }

  /// <summary>
  /// If it can be used right now
  /// </summary>
  bool IsAvailable { get; }

  /// <summary>
  /// Starts accepting connections, and answers with <see cref="INetworkLinkEvents.Started"/> or
  /// <see cref="INetworkLinkEvents.Failed"/>
  /// </summary>
  /// <param name="options">How to host, already checked</param>
  /// <param name="events">What to report to, for this link only</param>
  /// <returns>Will return the link, or null when it cannot even start</returns>
  INetworkLink? Host(HostOptions options, INetworkLinkEvents events);

  /// <summary>
  /// Connects to a host, and answers with <see cref="INetworkLinkEvents.Connected"/> or <see cref="INetworkLinkEvents.Failed"/>
  /// </summary>
  /// <param name="address">The address, without the connector's name</param>
  /// <param name="events">What to report to, for this link only</param>
  /// <returns>Will return the link, or null when it does not understand the address</returns>
  INetworkLink? Join(string address, INetworkLinkEvents events);
}
