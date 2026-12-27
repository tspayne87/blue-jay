namespace BlueJay.Networking;

/// <summary>
/// What <see cref="INetworkPeer"/> is doing
/// </summary>
public enum NetworkState
{
  /// <summary>
  /// Not in a session
  /// </summary>
  Offline,

  /// <summary>
  /// Setting up a session to host
  /// </summary>
  Starting,

  /// <summary>
  /// Connecting to a host, or waiting for its answer
  /// </summary>
  Joining,

  /// <summary>
  /// Hosting a session
  /// </summary>
  Hosting,

  /// <summary>
  /// In a session someone else hosts
  /// </summary>
  Joined,

  /// <summary>
  /// The host is gone and another player is taking over. Messages can still be dispatched, and are sent once that is done
  /// </summary>
  ChangingHost
}
