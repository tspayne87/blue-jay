using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using BlueJay.Networking.Connectors;
using BlueJay.Networking.LiteNetLib;
using BlueJay.Networking.LiteNetLib.Internal;
using BlueJay.Networking.Test;

namespace BlueJay.Networking.LiteNetLib.Test;

/// <summary>
/// Records what a real link reports, in order
/// </summary>
internal sealed class Recorder : INetworkLinkEvents
{
  private readonly List<object> _reports = new();

  public object[] Reports
  {
    get
    {
      lock (_reports)
        return _reports.ToArray();
    }
  }

  public byte[][] Received => Reports.OfType<byte[]>().ToArray();
  public int[] Connections => Reports.OfType<int>().ToArray();
  public SessionReason[] Ends => Reports.OfType<SessionReason>().ToArray();
  public string? Address => Reports.OfType<string>().LastOrDefault();

  public void Started(string address) => Add(address);
  public void Failed(SessionReason reason) => Add(reason);
  public void Connected(int connection) => Add(connection);
  void INetworkLinkEvents.Received(int connection, ReadOnlySpan<byte> data) => Add(data.ToArray());
  public bool HasRoom(int connection) => true;
  public void Disconnected(int connection, SessionReason reason) => Add(reason);
  public void Error(Exception exception) => Add(exception);

  private void Add(object report)
  {
    lock (_reports)
      _reports.Add(report);
  }
}

/// <summary>
/// Creates real links and closes them after the test
/// </summary>
internal sealed class RealLinks : IDisposable
{
  private readonly List<LiteNetLink> _links = new();

  public (LiteNetLink Link, Recorder Events, BadLayer Layer) Create(int port = 0, int maxQueued = 8192, int attempts = 5)
  {
    var events = new Recorder();
    var layer = new BadLayer(false);
    var link = new LiteNetLink(new LiteNetLibOptions
    {
      Port = port,
      MaxQueuedPackets = maxQueued,
      DisconnectTimeout = TimeSpan.FromSeconds(1.5),
      PingInterval = TimeSpan.FromMilliseconds(100),
      RetryDelay = TimeSpan.FromMilliseconds(20),
      MaxAttempts = attempts,
      Layer = () => layer
    }, events);
    _links.Add(link);
    return (link, events, layer);
  }

  /// <summary>
  /// A host and a client that are connected, both know the other as 1
  /// </summary>
  public ((LiteNetLink Link, Recorder Events, BadLayer Layer) Host, (LiteNetLink Link, Recorder Events, BadLayer Layer) Client) Pair(int maxQueued = 8192)
  {
    var host = Create(maxQueued: maxQueued);
    host.Link.Host();
    var client = Create(maxQueued: maxQueued);
    Join(client.Link, $"127.0.0.1:{host.Link.Net.LocalPort}");
    Until(() => host.Events.Connections.Length == 1 && client.Events.Connections.Length == 1);
    return (host, client);
  }

  public static void Join(LiteNetLink link, string address)
  {
    Assert.True(UdpAddress.TryParse(address, 0, out var places));
    link.Join(places);
  }

  /// <summary>
  /// Waits until something is so
  /// </summary>
  public static void Until(Func<bool> done, int seconds = 10)
  {
    var clock = Stopwatch.StartNew();
    while (!done())
    {
      Assert.True(clock.Elapsed.TotalSeconds < seconds, "It took too long");
      Thread.Sleep(2);
    }
  }

  private static int _lastPort = Random.Shared.Next(20_000, 40_000);

  /// <summary>
  /// A UDP port nobody uses. Not one the system picks, as it could give that to another test before this one uses it
  /// </summary>
  public static int FreePort()
  {
    while (true)
    {
      var port = Interlocked.Increment(ref _lastPort);
      using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { ExclusiveAddressUse = true };
      try
      {
        socket.Bind(new IPEndPoint(IPAddress.Any, port));
        return port;
      }
      catch (SocketException)
      {
        // Taken, so the next one
      }
    }
  }

  public void Dispose() => _links.ForEach(x => x.Dispose());
}
