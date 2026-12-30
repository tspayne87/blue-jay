using System.Diagnostics;
using System.Net;
using System.Reflection;
using BlueJay.Networking.Connectors;
using BlueJay.Networking.LiteNetLib;
using BlueJay.Networking.LiteNetLib.Internal;
using LiteNetLib;
using LiteNetLib.Layers;

namespace BlueJay.Networking.Test;

/// <summary>
/// Real connections on this computer, in the place of the core's network in memory. It counts what is sent and what arrives, so that
/// like in memory everything sent arrives with the next <see cref="Step"/>
/// </summary>
internal sealed class TestNetwork(bool isBad = false) : IDisposable
{
  public const int Timings = 6;

  /// <summary>
  /// The hosts by the name others join them with
  /// </summary>
  public readonly Dictionary<string, TestLink> Hosts = new();
  public readonly List<TestLink> Links = new();

  /// <summary>
  /// The real addresses behind the names
  /// </summary>
  public readonly Dictionary<string, string> Addresses = new();

  /// <summary>
  /// If what a player sent waits outside when there is no room, instead of ending the connection
  /// </summary>
  public readonly bool KeepsWhatHasNoRoom = false;

  /// <summary>
  /// If packets get lost, late and out of order
  /// </summary>
  public readonly bool IsBad = isBad;

  private int _onItsWay;
  private int _activity;

  /// <summary>
  /// Something was sent, or arrived
  /// </summary>
  public void Count(int change)
  {
    // Something given up on can still arrive. That must not hide what is sent next
    if (Interlocked.Add(ref _onItsWay, change) < 0)
      Interlocked.Increment(ref _onItsWay);
    Interlocked.Increment(ref _activity);
  }

  /// <summary>
  /// Waits until everything on its way arrived
  /// </summary>
  /// <returns>Will return false if nothing happened</returns>
  public bool Step()
  {
    // What never arrives, such as a message to someone who just left, is given up on after a while without anything happening
    var giveUp = IsBad ? 700 : 150;
    var quiet = IsBad ? 30 : 4;
    var before = _seen;
    var seen = Volatile.Read(ref _activity);
    var clock = Stopwatch.StartNew();
    while (true)
    {
      Thread.Sleep(1);
      var now = Volatile.Read(ref _activity);
      if (now != seen)
      {
        seen = now;
        clock.Restart();
      }
      var waiting = Volatile.Read(ref _onItsWay) > 0 || Links.Any(x => x.IsConnecting);
      if (clock.ElapsedMilliseconds >= (waiting ? giveUp : quiet))
        break;
    }
    Interlocked.Exchange(ref _onItsWay, 0);
    _seen = seen;
    return seen != before;
  }

  private int _seen;

  public void Dispose()
  {
    foreach (var link in Links)
      link.Dispose();
  }
}

/// <summary>
/// The real connector, using names for addresses like the one in memory
/// </summary>
internal sealed class TestConnector(TestNetwork network, string name = "memory") : INetworkConnector
{
  public string Name => name;
  public bool IsAvailable { get; set; } = true;
  public TestLink? Last;

  public INetworkLink? Host(HostOptions options, INetworkLinkEvents events)
  {
    Last = new TestLink(network, events);
    if (network.Hosts.ContainsKey(options.Name))
      events.Failed(SessionReason.Error);
    else
      Last.Host(options);
    return Last;
  }

  public INetworkLink? Join(string address, INetworkLinkEvents events)
  {
    if (address == "nonsense")
      return null;
    Last = new TestLink(network, events);
    if (address != "silent")
      Last.Join(network.Addresses.GetValueOrDefault(address, "127.0.0.1:9")); // Nobody is there
    return Last;
  }
}

/// <summary>
/// One side of a connection
/// </summary>
internal sealed class TestEnd
{
  public bool Open = true;
}

/// <summary>
/// The connections of one session
/// </summary>
internal sealed class TestLink : INetworkLink, INetworkLinkEvents
{
  private readonly TestNetwork _network;
  private readonly LiteNetLink _link;
  private readonly BadLayer _layer;
  private volatile bool _isJoining;
  private volatile string? _movingTo;
  private string _name = string.Empty;

  public readonly INetworkLinkEvents Events;
  public readonly Dictionary<int, TestEnd> Ends = new();
  public readonly HashSet<int> Full = new();
  public bool? Joinable;
  public bool Disposed;
  public bool CanHost = true;
  public int Attempts => _layer.ConnectRequests;

  public TestLink(TestNetwork network, INetworkLinkEvents events)
  {
    _network = network;
    Events = events;
    _layer = new BadLayer(network.IsBad);
    _link = new LiteNetLink(new LiteNetLibOptions
    {
      Port = 0,
      DisconnectTimeout = TimeSpan.FromSeconds(1.5),
      PingInterval = TimeSpan.FromMilliseconds(100),
      RetryDelay = TimeSpan.FromMilliseconds(20),
      MaxAttempts = network.IsBad ? 30 : 5,
      Layer = () => _layer
    }, this);
    _layer.Manager = _link.Net;
    network.Links.Add(this);
  }

  /// <summary>
  /// If a connection is about to be made
  /// </summary>
  public bool IsConnecting => !Disposed && !IsCutOff && (_isJoining || _movingTo is { } name && _network.Hosts.TryGetValue(name, out var host) && !host.IsCutOff);

  public bool IsCutOff
  {
    get => _layer.IsCutOff;
    set => _layer.IsCutOff = value;
  }

  public void Host(HostOptions options)
  {
    _name = options.Name;
    _link.Host();
  }

  public void Join(string address)
  {
    _isJoining = true;
    Assert.True(UdpAddress.TryParse(address, 0, out var places));
    _link.Join(places);
  }

  public void Update()
  {
    Assert.False(Disposed);
    _link.Update();
  }

  public bool Send(int connection, ReadOnlySpan<byte> data, Delivery delivery)
  {
    Assert.False(Disposed);
    Assert.True(SpinWait.SpinUntil(() => !_isJoining, 5000)); // Only tests that send by themselves have to wait
    if (Full.Contains(connection))
      return false;
    _network.Count(1); // First, as it can arrive before Send returns
    if (_link.Send(connection, data, delivery))
      return true;
    _network.Count(-1);
    return false;
  }

  public void Disconnect(int connection, SessionReason reason)
  {
    lock (Ends)
      if (!Ends.TryGetValue(connection, out var end) || !end.Open)
        return;
      else
        end.Open = false;
    _network.Count(1);
    _link.Disconnect(connection, reason);
  }

  public void SetJoinable(bool joinable) => _link.SetJoinable((Joinable = joinable).Value);
  public int? GetPing(int connection) => Ends.ContainsKey(connection) ? 40 + connection : null; // The real one is tested on its own

  public string? GetAddress(int connection)
  {
    if (!CanHost || _link.GetAddress(connection) is not { } address)
      return null;
    var port = int.Parse(address.Split(',')[0].Split(':')[^1]);
    var other = _network.Links.Single(x => x._link.Net.LocalPort == port);
    if (!other.CanHost)
      return null;
    _network.Addresses[other._name = $"link {_network.Links.IndexOf(other)}"] = address;
    return other._name;
  }

  public string GetSource(int connection) => _link.GetSource(connection);

  public void HandOver(int connection) => _link.HandOver(connection);

  public string MoveTo(string address)
  {
    Assert.DoesNotContain(Ends.Values, x => x.Open);
    _movingTo = address;
    _link.MoveTo(_network.Addresses[address]);
    return address;
  }

  public void TakeOver(HostOptions options)
  {
    Assert.DoesNotContain(Ends.Values, x => x.Open);
    if (CanHost)
      _link.TakeOver(options);
    else
      Events.Failed(SessionReason.Error);
  }

  /// <summary>
  /// Pulls the plug, and waits until both sides notice
  /// </summary>
  public void CutOff()
  {
    IsCutOff = true;
    var clock = Stopwatch.StartNew();
    while (_link.Remotes.Length > 0 || _network.Links.Any(x => !x.Disposed && x._link.Remotes.Any(y => y.Port == _link.Net.LocalPort)))
    {
      Assert.True(clock.ElapsedMilliseconds < 10_000);
      Thread.Sleep(5);
    }
  }

  public void Lose(SessionReason reason)
  {
    Assert.Equal(SessionReason.TimedOut, reason);
    CutOff();
  }

  public void Dispose()
  {
    if (Disposed)
      return;
    lock (Ends)
      foreach (var end in Ends.Values.Where(x => x.Open))
      {
        end.Open = false;
        _network.Count(1);
      }
    Disposed = true;
    foreach (var name in _network.Hosts.Where(x => x.Value == this).Select(x => x.Key).ToArray())
      _network.Hosts.Remove(name);
    _link.Dispose();
  }

  void INetworkLinkEvents.Started(string address)
  {
    _network.Hosts.Add(_name, this);
    _network.Addresses[_name] = address;
    Events.Started(_name);
  }

  void INetworkLinkEvents.Failed(SessionReason reason)
  {
    _isJoining = false;
    Events.Failed(reason);
    _network.Count(0);
  }

  void INetworkLinkEvents.Connected(int connection)
  {
    lock (Ends)
      Ends.Add(connection, new TestEnd());
    Events.Connected(connection);
    _isJoining = false;
    _movingTo = null;
    _network.Count(0);
  }

  void INetworkLinkEvents.Received(int connection, ReadOnlySpan<byte> data)
  {
    Events.Received(connection, data);
    _network.Count(-1);
  }

  bool INetworkLinkEvents.HasRoom(int connection) => Events.HasRoom(connection);

  void INetworkLinkEvents.Disconnected(int connection, SessionReason reason)
  {
    lock (Ends)
      Ends[connection].Open = false;
    Events.Disconnected(connection, reason);
    _network.Count(-1);
  }

  void INetworkLinkEvents.Error(Exception exception) => Events.Error(exception);
}

/// <summary>
/// Sits between LiteNetLib and the socket to lose and delay packets. LiteNetLib can do this too, but not in the released package
/// </summary>
internal sealed class BadLayer(bool isBad) : PacketLayerBase(0)
{
  // The kind of a LiteNetLib packet is in the first bits
  private const int ConnectRequest = 6;
  private const int Disconnect = 8;
  private const int ShutdownOk = 14;
  private static readonly MethodInfo SendRaw = typeof(LiteNetManager).GetMethod("SendRawCore", BindingFlags.Instance | BindingFlags.NonPublic)!;

  public volatile bool IsCutOff;
  public int ConnectRequests;
  public int Lost;
  public int Late;

  /// <summary>
  /// What to send late packets with
  /// </summary>
  public LiteNetManager Manager = null!;

  public override void ProcessInboundPacket(ref IPEndPoint endPoint, ref byte[] data, ref int length)
  {
    if (IsCutOff)
      length = 0;
  }

  public override void ProcessOutBoundPacket(ref IPEndPoint endPoint, ref byte[] data, ref int offset, ref int length)
  {
    var kind = data[offset] & 0x1F;
    if (kind == ConnectRequest)
      Interlocked.Increment(ref ConnectRequests);
    if (IsCutOff)
      length = 0;

    // Closing a socket right after a last word sends that once and never again, so losing it is a test of its own
    if (!isBad || length == 0 || kind is Disconnect or ShutdownOk)
      return;

    var luck = Random.Shared.Next(100);
    if (luck < 10)
    {
      Interlocked.Increment(ref Lost);
      length = 0;
    }
    else if (luck < 60)
    {
      Interlocked.Increment(ref Late);
      var copy = data.AsSpan(offset, length).ToArray();
      var to = new IPEndPoint(endPoint.Address, endPoint.Port);
      Task.Delay(Random.Shared.Next(1, 20)).ContinueWith(_ => SendRaw.Invoke(Manager, [copy, 0, copy.Length, to]));
      length = 0;
    }
  }
}
