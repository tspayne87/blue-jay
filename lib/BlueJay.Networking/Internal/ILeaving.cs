namespace BlueJay.Networking.Internal;

/// <summary>
/// Something a session still does after the game left it. Disposing it stops that right away
/// </summary>
internal interface ILeaving : IDisposable
{
  /// <summary>
  /// Goes on with it
  /// </summary>
  /// <param name="now">The current timestamp</param>
  /// <returns>Will return true when it is done</returns>
  bool Update(long now);
}
