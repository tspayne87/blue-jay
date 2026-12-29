namespace BlueJay.Shared.Games.Zones
{
  /// <summary>
  /// A place in the match. It stays when its player leaves, so the zones keep their color and the score stays on the screen
  /// </summary>
  /// <param name="PlayerId">The id of the player</param>
  /// <param name="Name">The name of the player</param>
  /// <param name="IsPlaying">If the player is still in the session</param>
  public readonly record struct ZoneSeat(int PlayerId, string Name, bool IsPlaying);
}
