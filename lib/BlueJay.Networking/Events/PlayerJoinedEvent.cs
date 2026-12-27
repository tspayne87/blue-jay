namespace BlueJay.Networking.Events;

/// <summary>
/// Sent when someone else joined the session. They missed every message before this, so this is where the host sends them the current
/// state of the game
/// </summary>
/// <remarks>
/// Send that state with <see cref="BlueJay.Events.Interfaces.IEventQueue.DispatchEventNow"/>. A normal dispatch goes out a frame
/// later, and a change sent in between would reach the player before the older state that undoes it
/// </remarks>
/// <param name="player">Who joined</param>
public sealed class PlayerJoinedEvent(NetworkPlayer player)
{
  /// <summary>
  /// Who joined
  /// </summary>
  public NetworkPlayer Player { get; } = player;
}
