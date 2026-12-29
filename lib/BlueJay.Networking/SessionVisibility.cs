namespace BlueJay.Networking;

/// <summary>
/// Who can find a session and join without being told about it. Only matters to connectors that show sessions to others
/// </summary>
public enum SessionVisibility
{
  /// <summary>
  /// Friends can join from their friends list
  /// </summary>
  Friends,

  /// <summary>
  /// Only players who are invited
  /// </summary>
  Private,

  /// <summary>
  /// Everyone, with <see cref="INetworkDirectory.Search"/>
  /// </summary>
  Public
}
