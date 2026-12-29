namespace BlueJay.Networking;

/// <summary>
/// A session someone else hosts
/// </summary>
/// <param name="Address">What to give <see cref="INetworkPeer.Join"/></param>
/// <param name="Name">The <see cref="HostOptions.Name"/>. Another player chose it, so it can be anything</param>
/// <param name="Players">How many players there were when it was found, with the host</param>
/// <param name="MaxPlayers">The most players</param>
public sealed record FoundSession(NetworkAddress Address, string Name, int Players, int MaxPlayers);
