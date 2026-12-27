namespace BlueJay.Networking.Events;

/// <summary>
/// Sent when a message could not be sent or read, or a connector threw an exception. The game keeps running, this is meant for logging
/// </summary>
/// <param name="exception">What went wrong</param>
/// <param name="player">The other player whose message it is about, if any</param>
public sealed class NetworkErrorEvent(Exception exception, NetworkPlayer? player = null)
{
  /// <summary>
  /// What went wrong
  /// </summary>
  public Exception Exception { get; } = exception;

  /// <summary>
  /// The other player whose message it is about, if any
  /// </summary>
  public NetworkPlayer? Player { get; } = player;
}
