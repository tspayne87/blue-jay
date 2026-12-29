using LiteNetLib.Layers;

namespace BlueJay.Networking.LiteNetLib;

/// <summary>
/// The settings for direct connections
/// </summary>
public sealed class LiteNetLibOptions
{
  /// <summary>
  /// The UDP port to host on, 11715 by default. If it is taken any free one is used, see <see cref="INetworkPeer.Address"/> for which.
  /// Also used when joining an address without a port. To play over the internet the host's router has to forward it
  /// </summary>
  public int Port { get; init; } = 11715;

  /// <summary>
  /// How long the other side may be silent before the connection counts as lost, 10 seconds by default. This works on its own threads, so
  /// a game that is loading is not silent
  /// </summary>
  public TimeSpan DisconnectTimeout { get; init; } = TimeSpan.FromSeconds(10);

  /// <summary>
  /// How long to wait before asking a host again to let us connect
  /// </summary>
  internal TimeSpan RetryDelay { get; init; } = TimeSpan.FromMilliseconds(250);

  /// <summary>
  /// How often to ask a host to let us connect before there is nobody
  /// </summary>
  internal int MaxAttempts { get; init; } = 20;

  /// <summary>
  /// How often to check that the other side is still there
  /// </summary>
  internal TimeSpan PingInterval { get; init; } = TimeSpan.FromSeconds(1);

  /// <summary>
  /// The most packets that may wait to be sent over one connection, each about 1 KB. The largest message takes about 450
  /// </summary>
  internal int MaxQueuedPackets { get; init; } = 8192;

  /// <summary>
  /// Creates what sees every packet, for tests that lose or delay them
  /// </summary>
  internal Func<PacketLayerBase>? Layer { get; init; }
}
