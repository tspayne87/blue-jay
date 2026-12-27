namespace BlueJay.Networking;

/// <summary>
/// Who may send a type of message
/// </summary>
public enum NetworkRule
{
  /// <summary>
  /// Every player
  /// </summary>
  Anyone,

  /// <summary>
  /// Only the host, for what the host decides. From anyone else it is dropped, and reported as a
  /// <see cref="Events.NetworkErrorEvent"/>
  /// </summary>
  HostOnly
}
