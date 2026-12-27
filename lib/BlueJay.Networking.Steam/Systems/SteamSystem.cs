using BlueJay.Component.System.Interfaces;
using BlueJay.Events.Interfaces;

namespace BlueJay.Networking.Steam.Systems;

/// <summary>
/// Runs Steam's callbacks every frame and sends them to the view as events. Add it to every view that uses Steam, a view
/// without it leaves callbacks waiting. Does nothing when Steam is not available
/// </summary>
public class SteamSystem : IUpdateSystem
{
  /// <summary>
  /// The connection to Steam
  /// </summary>
  private readonly SteamSession _session;

  /// <summary>
  /// The view's event queue
  /// </summary>
  private readonly IEventQueue _queue;

  /// <summary>
  /// Constructor to inject the session and the queue its callbacks go to
  /// </summary>
  /// <param name="session">The connection to Steam</param>
  /// <param name="queue">The view's event queue</param>
  public SteamSystem(SteamSession session, IEventQueue queue)
  {
    _session = session;
    _queue = queue;
  }

  /// <inheritdoc />
  public void OnUpdate() => _session.Update(_queue);
}
