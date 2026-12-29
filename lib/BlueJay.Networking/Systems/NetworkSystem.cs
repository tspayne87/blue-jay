using BlueJay.Component.System.Interfaces;
using BlueJay.Events.Interfaces;

namespace BlueJay.Networking.Systems;

/// <summary>
/// Connects a view to the network: sends every <see cref="NetworkMessage{T}"/> the view dispatches, and dispatches what came in each
/// frame. Add it once to every view that is shown during a session. In a view without it nothing is sent, and what comes in waits
/// </summary>
/// <remarks>
/// Unlike other events, what comes in reaches the listeners during this system's update, not a frame later. With Steam, add its system
/// before this one so messages do not wait a frame.
/// </remarks>
public class NetworkSystem : IUpdateSystem
{
  /// <summary>
  /// This player's side of the network
  /// </summary>
  private readonly NetworkPeer _peer;

  /// <summary>
  /// The searches for sessions
  /// </summary>
  private readonly NetworkDirectory _directory;

  /// <summary>
  /// The view's event queue
  /// </summary>
  private readonly IEventQueue _queue;

  /// <summary>
  /// Constructor to inject the network and the queue it is connected to
  /// </summary>
  /// <param name="peer">This player's side of the network</param>
  /// <param name="directory">The searches for sessions</param>
  /// <param name="queue">The view's event queue</param>
  public NetworkSystem(NetworkPeer peer, NetworkDirectory directory, IEventQueue queue)
  {
    _peer = peer;
    _directory = directory;
    _queue = queue;
    peer.Listen(queue);
  }

  /// <inheritdoc />
  public void OnUpdate()
  {
    _peer.Update(_queue);
    if (_peer.IsReceiving)
      _directory.Update(_queue);
  }
}
