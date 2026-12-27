namespace BlueJay.Networking.Steam.Events;

/// <summary>
/// Sent when handling a Steam callback or request threw an exception. The game keeps running, this is meant for logging
/// </summary>
/// <param name="exception">What was thrown</param>
public sealed class SteamErrorEvent(Exception exception)
{
  /// <summary>
  /// What was thrown
  /// </summary>
  public Exception Exception { get; } = exception;
}
