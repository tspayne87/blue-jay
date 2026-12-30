using System.Collections.Concurrent;
using BlueJay.Events.Interfaces;
using BlueJay.Networking.Connectors;
using BlueJay.Networking.Events;
using BlueJay.Networking.Internal;

namespace BlueJay.Networking;

/// <summary>
/// Asks the connectors for sessions and invites. Inject <see cref="INetworkDirectory"/> to use it
/// </summary>
/// <param name="connectors">The ways to reach other players</param>
/// <param name="peer">This player's side of the network</param>
public sealed class NetworkDirectory(IEnumerable<INetworkConnector> connectors, INetworkPeer peer) : INetworkDirectory
{
  /// <summary>
  /// The ways to reach other players
  /// </summary>
  private readonly INetworkConnector[] _connectors = connectors.ToArray();

  /// <summary>
  /// The connectors that did not answer yet
  /// </summary>
  private readonly HashSet<string> _searching = new();

  /// <summary>
  /// The answers that were not dispatched yet, filled from any thread
  /// </summary>
  private readonly ConcurrentQueue<SessionsFoundEvent> _found = new();

  /// <inheritdoc />
  public IReadOnlyList<string> Connectors => _connectors.Where(x => x.IsAvailable).Select(x => x.Name).ToArray();

  /// <inheritdoc />
  public bool IsSearching => _searching.Count > 0;

  /// <inheritdoc />
  public NetworkAddress? LaunchAddress
  {
    get
    {
      foreach (var connector in _connectors)
        if (connector is INetworkInvites { LaunchAddress: { } address })
          return new NetworkAddress(connector.Name, address);
      return null;
    }
  }

  /// <inheritdoc />
  public bool Search()
  {
    foreach (var connector in _connectors)
      if (connector is INetworkSearch search && connector.IsAvailable && _searching.Add(connector.Name))
        search.Search(sessions => _found.Enqueue(new SessionsFoundEvent(connector.Name, sessions.Select(Clean).ToArray())));
    return IsSearching;
  }

  /// <inheritdoc />
  public bool OpenInvite()
    => peer is { State: NetworkState.Hosting or NetworkState.Joined, Address: { } address }
      && _connectors.FirstOrDefault(x => x.Name == address.Connector) is INetworkInvites invites && invites.OpenInvite(address.Value);

  /// <summary>
  /// Makes the name of a session safe to show, as another player chose it
  /// </summary>
  private static FoundSession Clean(FoundSession session)
    => NetworkSession.CleanText(session.Name, NetworkSession.MaxTextLength) is var name && name == session.Name ? session : session with { Name = name };

  /// <summary>
  /// Dispatches the answers and invites that came in
  /// </summary>
  /// <param name="queue">The event queue of the view that is running</param>
  internal void Update(IEventQueue queue)
  {
    // A listener can switch views, and the rest is for the next one
    for (var count = _found.Count; count > 0 && peer.IsReceiving && _found.TryDequeue(out var found); --count)
    {
      _searching.Remove(found.Connector); // So a listener can search again
      queue.DispatchEventNow(found);
    }
    foreach (var connector in _connectors)
      if (peer.IsReceiving && connector is INetworkInvites invites && invites.TakeAccepted() is { } address)
        queue.DispatchEventNow(new InviteAcceptedEvent(new NetworkAddress(connector.Name, address)));
  }
}
