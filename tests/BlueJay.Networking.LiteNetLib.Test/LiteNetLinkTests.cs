using System.Net;
using System.Net.Sockets;
using BlueJay.Networking.LiteNetLib.Internal;
using LiteNetLib;
using LiteNetLib.Utils;

namespace BlueJay.Networking.LiteNetLib.Test;

/// <summary>
/// Tests for what only a real connection has
/// </summary>
public class LiteNetLinkTests
{
  [Fact]
  public void TheLargestMessagesArriveWhole()
  {
    using var links = new RealLinks();
    var (host, client) = links.Pair();
    var large = new byte[NetworkLimits.MaxReliableSize + NetworkLimits.HeaderSize];
    var small = new byte[NetworkLimits.MaxUnreliableSize + NetworkLimits.HeaderSize];
    new Random(1).NextBytes(large);
    new Random(2).NextBytes(small);
    Assert.True(host.Link.Send(1, large, Delivery.Reliable));
    Assert.True(host.Link.Send(1, [7], Delivery.Reliable));
    Assert.True(client.Link.Send(1, small, Delivery.Unreliable));
    Assert.True(client.Link.Send(1, large, Delivery.Reliable));
    RealLinks.Until(() => client.Events.Received.Length == 2 && host.Events.Received.Length == 2);
    Assert.Equal(large, client.Events.Received[0]);
    Assert.Equal([7], client.Events.Received[1]);
    Assert.Equal(small, host.Events.Received[0]);
    Assert.Equal(large, host.Events.Received[1]);
    Assert.False(client.Link.Send(1, new byte[2000], Delivery.Unreliable));
  }

  [Fact]
  public void AConnectionThatCannotKeepUpTakesNothingMore()
  {
    using var links = new RealLinks();
    var (host, client) = links.Pair(maxQueued: 500);
    client.Layer.IsCutOff = true;
    var sent = 0;
    while (sent < 100 && host.Link.Send(1, new byte[100_000], Delivery.Reliable))
      ++sent;
    Assert.InRange(sent, 5, 8);
    Assert.True(host.Link.Send(1, [1], Delivery.Unreliable));
  }

  [Fact]
  public void SilenceIsNoticedByBothSides()
  {
    using var links = new RealLinks();
    var (host, client) = links.Pair();
    client.Layer.IsCutOff = true;
    RealLinks.Until(() => host.Events.Ends.Length + client.Events.Ends.Length == 2);
    Assert.Equal(SessionReason.TimedOut, host.Events.Ends[0]);
    Assert.Equal(SessionReason.TimedOut, client.Events.Ends[0]);
    Assert.False(host.Link.Send(1, [1], Delivery.Reliable));
    Assert.Null(host.Link.GetPing(1));
    Assert.Null(host.Link.GetAddress(1));
  }

  [Fact]
  public void NobodyIsLostWhileTheGameIsFrozen()
  {
    using var links = new RealLinks();
    var (host, client) = links.Pair();
    Thread.Sleep(2500); // Longer than the timeout, without a single update
    Assert.Empty(host.Events.Ends);
    Assert.Empty(client.Events.Ends);
    Assert.InRange(host.Link.GetPing(1)!.Value, 0, 1000);
  }

  [Fact]
  public void TheReasonForClosingArrives()
  {
    using var links = new RealLinks();
    var (host, client) = links.Pair();
    host.Link.Disconnect(1, SessionReason.Kicked);
    host.Link.Disconnect(1, SessionReason.Kicked);
    RealLinks.Until(() => client.Events.Ends.Length == 1);
    Assert.Equal(SessionReason.Kicked, client.Events.Ends[0]);
    Thread.Sleep(50);
    Assert.Empty(host.Events.Ends); // Not reported to who did it

    (host, client) = links.Pair();
    client.Link.Dispose();
    RealLinks.Until(() => host.Events.Ends.Length == 1);
    Assert.Equal(SessionReason.Left, host.Events.Ends[0]);
    Assert.Empty(client.Events.Ends);
  }

  [Fact]
  public void NothingComesAfterTheEnd()
  {
    using var links = new RealLinks();
    for (var round = 0; round < 20; ++round)
    {
      var (host, client) = links.Pair();
      for (var i = 0; i < 200; ++i)
        client.Link.Send(1, [(byte)i], i % 2 == 0 ? Delivery.Reliable : Delivery.Unreliable);
      Thread.Sleep(round);
      client.Link.Disconnect(1, SessionReason.Left);
      RealLinks.Until(() => host.Events.Ends.Length == 1);
      Thread.Sleep(5);
      Assert.IsType<SessionReason>(host.Events.Reports[^1]);
      var reliable = host.Events.Received.Where(x => x[0] % 2 == 0).Select(x => (int)x[0]).ToArray();
      Assert.Equal(Enumerable.Range(0, reliable.Length).Select(x => x * 2), reliable);
    }
  }

  [Fact]
  public void AnEmptyPacketOnlyHarmsItsSender()
  {
    // LiteNetLib loses it, and what was sent together with it. The session never sends one, but anyone can
    using var links = new RealLinks();
    var (host, client) = links.Pair();
    var other = links.Create();
    RealLinks.Join(other.Link, $"127.0.0.1:{host.Link.Net.LocalPort}");
    RealLinks.Until(() => host.Events.Connections.Length == 2 && other.Events.Connections.Length == 1);
    for (var i = 0; i < 10; ++i)
    {
      client.Link.Send(1, [], Delivery.Reliable);
      client.Link.Send(1, [], Delivery.Unreliable);
      other.Link.Send(1, [1], Delivery.Reliable);
      host.Link.Send(2, [2], Delivery.Reliable);
    }
    RealLinks.Until(() => host.Events.Received.Count(x => x is [1]) == 10 && other.Events.Received.Length == 10);
  }

  [Fact]
  public void NobodyThereIsNotFound()
  {
    using var links = new RealLinks();
    var client = links.Create();
    RealLinks.Join(client.Link, $"127.0.0.1:{RealLinks.FreePort()}, 127.0.0.1:{RealLinks.FreePort()}, there-is-no-such-computer.invalid:5");
    RealLinks.Until(() => client.Events.Ends.Length > 0, 30);
    Thread.Sleep(50);
    Assert.Equal(SessionReason.NotFound, Assert.IsType<SessionReason>(Assert.Single(client.Events.Reports)));
  }

  [Fact]
  public void ANameCanBeUsedInsteadOfAnAddress()
  {
    using var links = new RealLinks();
    var host = links.Create();
    host.Link.Host();
    var client = links.Create();
    RealLinks.Join(client.Link, $"localhost:{host.Link.Net.LocalPort}");
    RealLinks.Until(() => client.Events.Connections.Length == 1);
    client.Link.Send(1, [1], Delivery.Reliable);
    RealLinks.Until(() => host.Events.Received.Length == 1);
  }

  [Fact]
  public void OneOfManyPlacesIsEnoughAndUsedOnce()
  {
    using var links = new RealLinks();
    var host = links.Create();
    host.Link.Host();
    var port = host.Link.Net.LocalPort;
    var places = UdpAddress.Local().Select(x => $"{x.Address}:{port}").Take(3).Prepend($"127.0.0.1:{port}").Prepend($"127.0.0.1:{RealLinks.FreePort()}");
    var client = links.Create();
    RealLinks.Join(client.Link, string.Join(',', places));
    RealLinks.Until(() => client.Events.Connections.Length == 1);
    Thread.Sleep(500);
    Assert.Equal([1], client.Events.Connections);
    Assert.Empty(client.Events.Ends);
    Assert.Single(host.Link.Remotes);
    client.Link.Send(1, [1], Delivery.Reliable);
    RealLinks.Until(() => host.Events.Received.Length == 1);
  }

  [Fact]
  public void OnePlaceSayingNoDoesNotStopTheOthers()
  {
    using var links = new RealLinks();
    using var saidNo = new ManualResetEventSlim();
    var listener = new EventBasedNetListener();
    listener.ConnectionRequestEvent += request =>
    {
      request.Reject();
      saidNo.Set();
    };
    var other = new NetManager(listener) { UnsyncedEvents = true };
    other.Start();
    var port = RealLinks.FreePort();
    var client = links.Create(attempts: 200);
    RealLinks.Join(client.Link, $"127.0.0.1:{other.LocalPort},127.0.0.1:{port}");
    Assert.True(saidNo.Wait(5000));
    Thread.Sleep(100);
    links.Create(port).Link.Host();
    RealLinks.Until(() => client.Events.Reports.Length > 0);
    other.Stop();
    Assert.Equal([1], client.Events.Connections);
    Assert.Empty(client.Events.Ends);
  }

  [Fact]
  public void AnotherPortIsUsedWhenItIsTaken()
  {
    using var links = new RealLinks();
    var port = RealLinks.FreePort();
    var first = links.Create(port);
    var second = links.Create(port);
    first.Link.Host();
    second.Link.Host();
    Assert.EndsWith($":{port}", first.Events.Address);
    Assert.False(second.Events.Address!.EndsWith($":{port}"));

    // What others are told works
    var client = links.Create();
    RealLinks.Join(client.Link, second.Events.Address);
    RealLinks.Until(() => second.Events.Connections.Length == 1);
  }

  [Fact]
  public void AClientLetsNobodyInUntilItTakesOver()
  {
    using var links = new RealLinks();
    var host = links.Create();
    host.Link.Host();
    var next = links.Create();
    var other = links.Create();
    RealLinks.Join(next.Link, host.Events.Address!);
    RealLinks.Until(() => host.Events.Connections.Length == 1 && next.Events.Connections.Length == 1);
    RealLinks.Join(other.Link, host.Events.Address!);
    RealLinks.Until(() => host.Events.Connections.Length == 2 && other.Events.Connections.Length == 1);
    Assert.Equal((host.Link.GetSource(1), string.Empty), (host.Link.GetSource(2), host.Link.GetSource(3)));
    Assert.NotEmpty(host.Link.GetSource(1));
    var address = host.Link.GetAddress(1)!;
    Assert.InRange(address.Split(',').Length, 1, UdpAddress.MaxPlaces);
    host.Link.Dispose();
    RealLinks.Until(() => next.Events.Ends.Length == 1 && other.Events.Ends.Length == 1);

    // Asks for longer than one connection attempt lasts
    other.Link.MoveTo(address);
    for (var i = 0; i < 40; ++i)
    {
      other.Link.Update();
      Thread.Sleep(10);
    }
    Assert.Single(other.Events.Connections);
    Assert.Single(next.Events.Connections);

    next.Link.TakeOver(new HostOptions());
    RealLinks.Until(() =>
    {
      other.Link.Update();
      return other.Events.Connections.Length == 2 && next.Events.Connections.Length >= 2;
    });
    other.Link.Send(2, [1], Delivery.Reliable);
    RealLinks.Until(() => next.Events.Received.Length == 1);
  }

  [Fact]
  public void OtherProgramsAreIgnored()
  {
    using var links = new RealLinks();
    var host = links.Create();
    host.Link.Host();
    var to = new IPEndPoint(IPAddress.Loopback, host.Link.Net.LocalPort);
    using var socket = new UdpClient();
    var random = new Random(3);
    for (var i = 0; i < 2000; ++i)
    {
      var garbage = new byte[random.Next(0, 60)];
      random.NextBytes(garbage);
      if (garbage.Length > 0)
        garbage[0] = (byte)random.Next(32);
      socket.Send(garbage, to);
    }

    var other = new NetManager(new EventBasedNetListener()) { ReconnectDelay = 20, MaxConnectAttempts = 3 };
    other.Start();
    var request = new NetDataWriter(); // Like ours, except for the name
    request.Put("SomethingElse");
    request.Put(string.Empty);
    other.Connect(to, request);
    Thread.Sleep(200);
    Assert.Equal(0, other.ConnectedPeersCount);
    other.Stop();
    Assert.Empty(host.Events.Connections);

    var client = links.Create();
    RealLinks.Join(client.Link, host.Events.Address!);
    RealLinks.Until(() => host.Events.Connections.Length == 1);
  }

  [Theory]
  [InlineData("127.0.0.1", "127.0.0.1:5000,192.168.1.9:5000", "127.0.0.1:5000 192.168.1.9:5000")]
  [InlineData("192.168.1.5", "127.0.0.1:5000", "127.0.0.1:5000")] // The host is on this computer
  [InlineData("192.168.1.7", "127.0.0.1:5000,192.168.1.7:5000", "192.168.1.7:5000")]
  [InlineData("192.168.1.7", "10.8.0.3:5000", "10.8.0.3:5000")] // Another network the host may be on too
  [InlineData("192.168.1.7", "192.168.1.1:53,192.168.1.1:80", "")] // The router
  [InlineData("192.168.1.7", "192.168.1.255:5000,224.0.0.1:5000", "")] // Everyone at once
  [InlineData("8.8.8.8", "9.9.9.9:5000,192.168.1.9:5000", "9.9.9.9:5000 192.168.1.9:5000")] // Next host in the same home
  [InlineData("8.8.8.8", "127.0.0.1:5000,10.0.0.1:5000,172.16.0.1:5000", "")]
  [InlineData("8.8.8.8", "9.9.9.9:5000,9.9.9.8:5000,9.9.9.7:5000", "9.9.9.9:5000")]
  [InlineData("8.8.8.8", "[::ffff:127.0.0.1]:5000,[::1]:5000,[fe80::1]:5000,[ff02::1]:5000,[::ffff:10.0.0.1]:5000", "")]
  [InlineData("8.8.8.8", "[2001:db8::1]:5000", "[2001:db8::1]:5000")]
  public void OnlyPlacesThatCanBeTheNextHostAreUsed(string host, string places, string expected)
  {
    var found = UdpAddress.Reachable(UdpAddress.ParseIPs(places), IPAddress.Parse(host), (IPAddress.Parse("192.168.1.5"), 24));
    Assert.Equal(expected, string.Join(' ', found));
  }

  [Fact]
  public void AClientCanOnlyNamePlacesOnItsOwnNetwork()
  {
    using var links = new RealLinks();
    var host = links.Create();
    host.Link.Host();
    var listener = new EventBasedNetListener();
    var other = new NetManager(listener) { UnsyncedEvents = true };
    listener.PeerConnectedEvent += peer =>
    {
      var places = new NetDataWriter();
      places.Put("9.9.9.9:5000,10.1.2.3:5000,127.0.0.1:6000,8.8.8.8:53");
      peer.Send(places, DeliveryMethod.ReliableOrdered);
      peer.Send([1], DeliveryMethod.ReliableOrdered);
    };
    other.Start();
    other.Connect("127.0.0.1", host.Link.Net.LocalPort, "BlueJay");
    RealLinks.Until(() => host.Events.Received.Length > 0);
    var address = host.Link.GetAddress(1);
    var port = other.LocalPort;
    other.Stop();
    Assert.Equal([1], Assert.Single(host.Events.Received)); // The places are not for the session
    Assert.Equal($"127.0.0.1:{port},10.1.2.3:5000", address);
  }

  [Fact]
  public void WhoAsksToConnectSaysNothingAboutTheirNetwork()
  {
    using var links = new RealLinks();
    var asked = new System.Collections.Concurrent.ConcurrentQueue<int>();
    var listener = new EventBasedNetListener();
    listener.ConnectionRequestEvent += request =>
    {
      request.Data.GetString();
      asked.Enqueue(request.Data.AvailableBytes);
      request.Reject();
    };
    var other = new NetManager(listener) { UnsyncedEvents = true };
    other.Start();
    RealLinks.Join(links.Create().Link, $"127.0.0.1:{other.LocalPort}");
    RealLinks.Until(() => !asked.IsEmpty);
    other.Stop();
    Assert.All(asked, x => Assert.Equal(0, x));
  }

  [Theory]
  [InlineData("192.168.1.5", "192.168.1.5:11715")]
  [InlineData(" 192.168.1.5:80 ", "192.168.1.5:80")]
  [InlineData("192.168.1.5,10.0.0.1:5", "192.168.1.5:11715 10.0.0.1:5")]
  [InlineData("::1", "[::1]:11715")]
  [InlineData("[::1]:80", "[::1]:80")]
  [InlineData("game.example.com:80", "Unspecified/game.example.com:80")]
  [InlineData("localhost", "Unspecified/localhost:11715")]
  [InlineData("", null)]
  [InlineData(",", null)]
  [InlineData("1234", null)]
  [InlineData("0.0.0.0:5", null)]
  [InlineData("255.255.255.255:5", null)]
  [InlineData("192.168.1.5:99999", null)]
  [InlineData("localhost:0", null)]
  [InlineData("localhost:x", null)]
  [InlineData("not a name", null)]
  [InlineData("192.168.1.5,not a name", null)]
  [InlineData("1.1.1.1,1.1.1.1,1.1.1.1,1.1.1.1,1.1.1.1,1.1.1.1,1.1.1.1,1.1.1.1,1.1.1.1", null)]
  public void AddressesAreRead(string text, string? expected)
  {
    var read = UdpAddress.TryParse(text, 11715, out var places);
    Assert.Equal(expected != null, read);
    if (read)
      Assert.Equal(expected, string.Join(' ', places));
  }

  [Fact]
  public void AddressesFromOthersAreNeverLookedUp()
    => Assert.Equal([IPEndPoint.Parse("10.0.0.1:5")], UdpAddress.ParseIPs("game.example.com:80,10.0.0.1:5,10.0.0.1,nonsense,0.0.0.0:5,,10.0.0.1:5"));
}
