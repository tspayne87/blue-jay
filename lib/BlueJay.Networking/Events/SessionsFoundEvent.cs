namespace BlueJay.Networking.Events;

/// <summary>
/// Sent when a search is done, once for each connector that searched, see <see cref="INetworkDirectory.Search"/>
/// </summary>
/// <param name="connector">The name of the connector</param>
/// <param name="sessions">What it found, can be empty</param>
public sealed class SessionsFoundEvent(string connector, IReadOnlyList<FoundSession> sessions)
{
  /// <summary>
  /// The name of the connector
  /// </summary>
  public string Connector { get; } = connector;

  /// <summary>
  /// What it found, can be empty. Replaces what the same connector found before
  /// </summary>
  public IReadOnlyList<FoundSession> Sessions { get; } = sessions;
}
