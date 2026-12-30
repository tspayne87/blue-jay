using BlueJay.Networking.Connectors;
using BlueJay.Networking.Events;
using BlueJay.Networking.Internal;

namespace BlueJay.Networking.Test;

/// <summary>
/// Tests for packets a session would never send. They may cost the sender their connection, and nobody else anything
/// </summary>
public class BrokenPacketTests : NetworkTests
{
  private static byte[] Hello(string name = "Eve") => new PacketWriter().Start(PacketKind.Hello)
    .Bytes("BJNT"u8).Byte(1).Text("game").Text("1").Text(name).Packet.ToArray();

  public static TheoryData<byte[]> BadFirstPackets => new()
  {
#if !REAL_NETWORK // LiteNetLib does not deliver these
    Array.Empty<byte>(),
#endif
    new byte[] { 0 },
    new byte[] { (byte)PacketKind.Hello },
    new byte[] { (byte)PacketKind.ToHost, 1, 0, 1, 0, 0, 0 },
    new byte[] { (byte)PacketKind.Welcome, 0, 0, 0, 0 },
    "\u0001HTTP/1.1"u8.ToArray(),
    Hello()[..^1],
    new[] { Hello(), new byte[] { 1 } }.SelectMany(x => x).ToArray(),
    new[] { new byte[] { (byte)PacketKind.Hello | 0x80 }, Hello()[1..] }.SelectMany(x => x).ToArray()
  };

  [Theory]
  [MemberData(nameof(BadFirstPackets))]
  public void ABadHelloClosesTheConnection(byte[] packet)
  {
    using var world = NewWorld();
    var host = world.Host();
    var (link, events) = world.Raw();
    link.Send(1, packet, Delivery.Reliable);
    world.Frames();
    Assert.Equal(SessionReason.Error, events.Ended);
    Assert.Empty(host.View.Events);
    Assert.Equal(["Host"], host.Names);
  }

  public static TheoryData<byte[]> BadClientPackets => new()
  {
#if !REAL_NETWORK // LiteNetLib does not deliver these
    Array.Empty<byte>(),
#endif
    Hello(),
    new byte[] { 77 },
    new byte[] { (byte)PacketKind.ToHost },
    new byte[] { (byte)PacketKind.ToHost, 1 },
    new byte[] { (byte)PacketKind.ToEveryone, 1 },
    new byte[] { (byte)PacketKind.ToPlayer, 1, 0, 1 },
    new byte[] { (byte)PacketKind.ToPlayer, 2, 0, 1, 0, 1, 0, 0, 0 }, // To itself
    new byte[] { (byte)PacketKind.Ready },
    new byte[] { (byte)PacketKind.Ready, 2 },
    new byte[] { (byte)PacketKind.PlayerReady, 1, 0, 1 },
    new byte[] { (byte)PacketKind.PlayerJoined, 9, 0, 1, 0, 65 },
    new byte[] { (byte)PacketKind.PlayerLeft, 1, 0, 1 },
    new byte[] { (byte)PacketKind.Message, 1, 0, 1, 0, 1, 0, 0, 0 }, // Pretending to be Ann
    new[] { new byte[] { (byte)PacketKind.ToHost | 0x80, 3, 0 }, new byte[NetworkLimits.MaxUnreliableSize + 1] }.SelectMany(x => x).ToArray()
  };

  [Theory]
  [MemberData(nameof(BadClientPackets))]
  public void ABadPacketRemovesOnlyItsSender(byte[] packet)
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var (link, events) = world.Raw();
    link.Send(1, Hello(), Delivery.Reliable);
    world.Frames();
    Assert.Equal(["Host", "Ann", "Eve"], ann.Names);

    link.Send(1, packet, Delivery.Reliable);
    world.Frames();
    Assert.Equal(SessionReason.Error, events.Ended);
    foreach (var game in new[] { host, ann })
    {
      Assert.Equal(["Host", "Ann"], game.Names);
      Assert.Equal(SessionReason.Error, game.Got<PlayerLeftEvent>().Reason);
      Assert.Empty(game.Numbers);
    }
  }

  /// <summary>
  /// Messages with the right shape but nothing in them that makes sense: the id of the type, and what comes after it
  /// </summary>
  public static TheoryData<byte[]> BadMessages => new()
  {
    new byte[] { 99, 0 }, // No such type
    new byte[] { 1, 0, 1, 0 }, // A number needs four bytes
    new byte[] { 1, 0, 1, 0, 0, 0, 0 }, // And no more
    new byte[] { 2, 0, 1, 0, 0, 0 }, // Host only
    new byte[] { 3, 0, 255, 255, 255, 127 }, // Two gigabytes follow
    new byte[] { 3, 0, 255, 255, 255, 255 }
  };

  [Theory]
  [MemberData(nameof(BadMessages))]
  public void ABadMessageIsReportedAndGoesNoFurther(byte[] message)
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    foreach (var kind in new[] { PacketKind.ToHost, PacketKind.ToEveryone })
      ann.Connector.Last!.Send(1, [(byte)kind, .. message], Delivery.Reliable);
    world.Frames();

    var errors = host.View.Events.Cast<NetworkErrorEvent>().ToArray();
    Assert.Equal(2, errors.Length);
    Assert.All(errors, x => Assert.Same(host.Player("Ann"), x.Player));
    Assert.Empty(ann.View.Events);
    Assert.Empty(bob.View.Events);
    Assert.Equal(["Host", "Ann", "Bob"], bob.Names); // It may be a bug of the game, so nobody is removed
  }

  [Fact]
  public void AHostOnlyMessageIsNotPassedOnToOnePlayer()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    ann.Connector.Last!.Send(1, [(byte)PacketKind.ToPlayer, 2, 0, 2, 0, 1, 0, 0, 0], Delivery.Reliable);
    ann.Connector.Last!.Send(1, [(byte)PacketKind.ToPlayer, 2, 0, 99, 0], Delivery.Reliable);
    world.Frames();
    Assert.Equal(2, host.View.Events.OfType<NetworkErrorEvent>().Count());
    Assert.Empty(bob.View.Events);
  }

  [Fact]
  public void AMessageToSomeoneWhoLeftIsNoMistake()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    bob.Peer.Leave();
    ann.Say(NetworkMessage.To(ann.Player("Bob"), new Number(1)));
    world.Frames();
    Assert.Equal(["Host", "Ann"], host.Names);
    Assert.Equal(NetworkState.Joined, ann.Peer.State);
  }

  [Fact]
  public void AFloodBeforeTheHelloIsCutOff()
  {
    using var world = NewWorld();
    world.Host();
    var (link, events) = world.Raw();
    for (var i = 0; i < 100; ++i)
      link.Send(1, new byte[1000], Delivery.Reliable);
    world.Network.Step();
    Assert.True(world.Games[0].Connector.Last!.Events is NetworkInbox { Count: < 10 });
    world.Frames();
    Assert.Equal(SessionReason.Error, events.Ended);
  }

  [Fact]
  public void AClientThatCannotKeepUpIsRemovedWhenItMissesSomething()
  {
    using var world = NewWorld();
    var host = world.Host();
    world.Join("Ann");
    var bob = world.Join("Bob");
    host.Connector.Last!.Full.Add(1); // Ann

    var eve = world.Add("Eve");
    eve.Peer.Join(NetworkWorld.Room);
    world.Frames();
    foreach (var game in new[] { host, bob, eve })
      Assert.Equal(["Host", "Bob", "Eve"], game.Names);
  }

  /// <summary>
  /// A host's own mistakes, sent to a real client
  /// </summary>
  public static TheoryData<byte[]> BadHostPackets => new()
  {
#if !REAL_NETWORK // LiteNetLib does not deliver these
    Array.Empty<byte>(),
#endif
    new byte[] { (byte)PacketKind.Message },
    new byte[] { (byte)PacketKind.Message, 0, 0, 1 },
    new byte[] { (byte)PacketKind.Message, 9, 0, 1, 0, 1, 0, 0, 0 }, // Reliable, so the sender has to be known
    new byte[] { (byte)PacketKind.Message, 1, 0, 1, 0, 1, 0, 0, 0 }, // From the client itself
    new byte[] { (byte)PacketKind.Welcome, 1, 0, 0, 0, 0, 0 },
    new byte[] { (byte)PacketKind.PlayerLeft, 0, 0, 1 }, // The host
    new byte[] { (byte)PacketKind.PlayerLeft, 1, 0, 1 }, // The client itself
    new byte[] { (byte)PacketKind.PlayerLeft, 5, 0, 1 }, // Nobody
    new byte[] { (byte)PacketKind.PlayerJoined, 1, 0, 1, 0, 65 }, // Taken
    new byte[] { (byte)PacketKind.PlayerJoined, 5, 0, 9, 0, 65 },
    new byte[] { (byte)PacketKind.PlayerReady, 1, 0, 1 }, // The client itself
    new byte[] { (byte)PacketKind.PlayerReady, 5, 0, 1 },
    new byte[] { (byte)PacketKind.ToEveryone, 1, 0, 1, 0, 0, 0 }
  };

  [Theory]
  [MemberData(nameof(BadHostPackets))]
  public void ABadPacketFromTheHostEndsTheSession(byte[] packet)
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    host.Connector.Last!.Send(1, packet, Delivery.Reliable);
    world.Frames();
    Assert.Equal(SessionReason.Error, ann.Got<PeerEndedEvent>().Reason);
    Assert.Equal(NetworkState.Offline, ann.Peer.State);
  }

  [Fact]
  public void AWelcomeThatMakesNoSenseFails()
  {
    // The local id is 1 and the host's is 0. Without the host, without us, and the same id twice
    foreach (var ids in new[] { new[] { 1, 2 }, new[] { 0, 2 }, new[] { 0, 1, 1 } })
    {
      using var world = NewWorld();
      var events = new RawEvents();
      var link = new TestConnector(world.Network).Host(new HostOptions { Name = "room" }, events)!;
      world.Network.Step();
      var ann = world.Add("Ann");
      ann.Peer.Join(NetworkWorld.Room);
      world.Network.Step();
      var writer = new PacketWriter().Start(PacketKind.Welcome).Number(1).Number(0).Number(ids.Length);
      foreach (var id in ids)
        writer.Number(id).Byte(0).Text("x");
      link.Send(1, writer.Packet, Delivery.Reliable);
      world.Frames();
      Assert.Equal(SessionReason.Error, ann.Got<PeerFailedEvent>().Reason);
    }
  }

  [Fact]
  public void AHostCannotNameMorePlayersThanTheSessionHolds()
  {
    using var world = NewWorld();
    var link = new TestConnector(world.Network).Host(new HostOptions { Name = "room" }, new RawEvents())!;
    world.Network.Step();
    var ann = world.Add("Ann");
    ann.Peer.Join(NetworkWorld.Room);
    world.Network.Step();

    // Says the session holds two, then lists three players in it
    var writer = new PacketWriter().Start(PacketKind.Welcome)
      .Number(1).Number(0).Number(5).Bytes(new byte[16]).Number(2).Flag(true).Text("room").Number(3);
    foreach (var (id, name) in new[] { (0, "Host"), (1, "Ann"), (2, "Eve") })
      writer.Number(id).Flag(false).Text(name);
    link.Send(1, writer.Packet, Delivery.Reliable);
    world.Frames();

    Assert.Equal(SessionReason.Error, ann.Got<PeerFailedEvent>().Reason);
    Assert.Equal(NetworkState.Offline, ann.Peer.State);
  }

  [Fact]
  public void UnreliableMessagesCanOvertakeTheWelcome()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Add("Ann");
    ann.Peer.Join(NetworkWorld.Room);
    world.Network.Step();
    host.Connector.Last!.Send(1, [(byte)PacketKind.Message | 0x80, 0, 0, 3, 0, 0, 0, 0, 0], Delivery.Unreliable);
    world.Frames();
    Assert.Equal(NetworkState.Joined, ann.Peer.State);
    host.Connector.Last!.Send(1, [(byte)PacketKind.Message | 0x80, 9, 0, 3, 0, 0, 0, 0, 0], Delivery.Unreliable); // Sender not known yet
    world.Frames();
    Assert.Equal(NetworkState.Joined, ann.Peer.State);
    Assert.IsType<PeerStartedEvent>(Assert.Single(ann.View.Events));
  }

  [Fact]
  public void RandomPacketsNeverThrow()
  {
    var random = new Random(1234);
    for (var round = 0; round < TestNetwork.Timings; ++round)
    {
      using var world = NewWorld();
      var host = world.Host();
      var ann = world.Join("Ann");
      var toHost = random.Next(2) == 0;
      INetworkLink link = toHost ? ann.Connector.Last! : host.Connector.Last!;
      for (var i = 0; i < 10; ++i)
      {
        var packet = new byte[random.Next(0, 12)];
        for (var x = 0; x < packet.Length; ++x)
          packet[x] = (byte)(random.Next(2) == 0 ? random.Next(0, 6) : random.Next(256)); // Small ones are more often valid
        if (packet.Length > 0)
          packet[0] = (byte)(random.Next(0, 13) | (random.Next(4) == 0 ? 0x80 : 0));
        link.Send(1, packet, Delivery.Reliable);
      }
      world.Frames(3);
      Assert.Equal(NetworkState.Hosting, host.Peer.State);
    }
  }
}
