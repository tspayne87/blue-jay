using BlueJay.Networking.Connectors;
using BlueJay.Networking.Events;
using BlueJay.Networking.Internal;

namespace BlueJay.Networking.Test;

/// <summary>
/// Tests for starting and joining sessions, and every way that is refused
/// </summary>
public class JoiningTests : NetworkTests
{
  [Fact]
  public void HostingPutsTheHostInTheSession()
  {
    using var world = NewWorld();
    var game = world.Add("Ann");
    Assert.True(game.Peer.Host(new HostOptions { Name = "room" }));
    Assert.Equal(NetworkState.Starting, game.Peer.State);
    Assert.Null(game.Peer.Address);
    world.Frames();

    Assert.Same(game.Peer.LocalPlayer, game.Got<PeerStartedEvent>().Player);
    Assert.Equal(NetworkWorld.Room, game.Peer.Address);
    Assert.Equal(NetworkState.Hosting, game.Peer.State);
    Assert.Equal(["Ann"], game.Names);
    Assert.Same(game.Peer.LocalPlayer, game.Peer.HostPlayer);
    Assert.True(game.Peer.LocalPlayer.IsHost && game.Peer.LocalPlayer.IsLocal);
  }

  [Fact]
  public void EveryoneSeesTheSamePlayers()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Add("Bob");
    bob.Peer.Join(NetworkWorld.Room);
    world.Frames();

    foreach (var game in world.Games)
    {
      Assert.Equal(["Host", "Ann", "Bob"], game.Names);
      Assert.Equal([0, 1, 2], game.Peer.Players.Select(x => x.Id));
      Assert.Equal("Host", game.Peer.HostPlayer.Name);
    }
    Assert.Equal("Bob", host.Got<PlayerJoinedEvent>().Player.Name);
    Assert.Equal("Bob", ann.Got<PlayerJoinedEvent>().Player.Name);
    Assert.IsType<PeerStartedEvent>(Assert.Single(bob.View.Events)); // The others were there before
    Assert.Equal("Bob", bob.Peer.LocalPlayer.Name);
    Assert.False(bob.Peer.LocalPlayer.IsHost || bob.Peer.IsHost);
    Assert.True(host.Peer.IsHost);
    Assert.Same(bob.Peer.LocalPlayer, bob.Got<PeerStartedEvent>().Player);
  }

  [Theory]
  [InlineData("other", "1", SessionReason.WrongGame)]
  [InlineData("game", "2", SessionReason.WrongVersion)]
  public void AnotherGameOrVersionIsRefused(string gameId, string version, SessionReason reason)
  {
    using var world = NewWorld();
    var host = world.Host();
    var game = world.Add("Ann", gameId, version);
    game.Peer.Join(NetworkWorld.Room);
    world.Frames();

    Assert.Equal(reason, game.Got<PeerFailedEvent>().Reason);
    Assert.Single(game.View.Events);
    Assert.Equal(NetworkState.Offline, game.Peer.State);
    Assert.Empty(host.View.Events);
    Assert.All(host.Connector.Last!.Ends.Values, x => Assert.False(x.Open));
  }

  [Fact]
  public void AFullSessionRefusesUntilSomeoneLeaves()
  {
    using var world = NewWorld();
    world.Host(maxPlayers: 2);
    var ann = world.Join("Ann");
    var bob = world.Add("Bob");
    bob.Peer.Join(NetworkWorld.Room);
    world.Frames();
    Assert.Equal(SessionReason.Full, bob.Got<PeerFailedEvent>().Reason);

    ann.Peer.Leave();
    world.Frames();
    Assert.True(bob.Peer.Join(NetworkWorld.Room));
    world.Frames();
    Assert.Equal(NetworkState.Joined, bob.Peer.State);
    Assert.Equal(2, bob.Peer.LocalPlayer.Id); // Not the id Ann had
  }

  [Fact]
  public void TheHostCanStopOthersFromJoining()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    Assert.False(ann.Peer.SetJoinable(false));
    Assert.True(host.Peer.SetJoinable(false));
    Assert.False(host.Connector.Last!.Joinable);

    var bob = world.Add("Bob");
    bob.Peer.Join(NetworkWorld.Room);
    world.Frames();
    Assert.Equal(SessionReason.NotJoinable, bob.Got<PeerFailedEvent>().Reason);
    Assert.Equal(NetworkState.Joined, ann.Peer.State);
  }

  [Fact]
  public void NothingAtTheAddressFails()
  {
    using var world = NewWorld();
    var game = world.Add("Ann");
    Assert.True(game.Peer.Join(new NetworkAddress("memory", "nowhere")));
    world.Frames();
    Assert.Equal(SessionReason.NotFound, game.Got<PeerFailedEvent>().Reason);
  }

  [Fact]
  public void AHostThatNeverAnswersTimesOut()
  {
    using var world = NewWorld();
    var game = world.Add("Ann");
    game.Peer.Join(new NetworkAddress("memory", "silent"));
    world.Clock.Advance(19);
    game.Frame();
    Assert.Empty(game.View.Events);
    world.Clock.Advance(2);
    game.Frame();
    Assert.Equal(SessionReason.TimedOut, game.Got<PeerFailedEvent>().Reason);
    Assert.True(game.Connector.Last!.Disposed);
  }

  [Fact]
  public void CallsThatCannotStartReturnFalseWithoutEvents()
  {
    using var world = NewWorld();
    var game = world.Add("Ann");
    Assert.False(game.Peer.Join(new NetworkAddress("memory", "nonsense")));
    Assert.False(game.Peer.Join(new NetworkAddress("steam", "1")));
    Assert.False(game.Peer.Join(default));
    Assert.False(game.Peer.Host(new HostOptions { Connector = "steam" }));
    game.Connector.IsAvailable = false;
    Assert.False(game.Peer.Host(new HostOptions()));
    game.Peer.Leave();
    game.Frame();
    Assert.Empty(game.View.Events);

    game.Connector.IsAvailable = true;
    Assert.True(game.Peer.Host(new HostOptions { Name = "room" }));
    Assert.False(game.Peer.Host(new HostOptions { Name = "second" }));
    Assert.False(game.Peer.Join(NetworkWorld.Room));
  }

  [Fact]
  public void HostingUsesTheFirstAvailableConnectorOrTheNamedOne()
  {
    var network = new TestNetwork();
    var first = new TestConnector(network, "first") { IsAvailable = false };
    var second = new TestConnector(network, "second");
    var third = new TestConnector(network, "third");
    var options = new NetworkOptions { GameId = "game" };
    using (var session = new NetworkPeer(options, [first, second, third], [], new FakeClock()))
    {
      Assert.True(session.Host(new HostOptions { Name = "a" }));
      Assert.NotNull(second.Last);
    }
    using (var session = new NetworkPeer(options, [first, second, third], [], new FakeClock()))
      Assert.True(session.Host(new HostOptions { Name = "b", Connector = "third" }));
    Assert.NotNull(third.Last);
    Assert.Null(first.Last);
    Assert.Throws<ArgumentException>(() => new NetworkPeer(options, [second, second], [], new FakeClock()));
  }

  [Fact]
  public void NamesAreCleaned()
  {
    using var world = NewWorld();
    var host = world.Host();
    world.Join("  An\nn\0 ");
    Assert.Contains("Ann", host.Names);
    world.Join("   ");
    Assert.Contains("Player", host.Names);
    world.Join(new string('x', 31) + "😀");
    Assert.Contains(new string('x', 31), host.Names);
  }

  [Fact]
  public void AConnectionThatSaysNothingIsClosed()
  {
    using var world = NewWorld();
    world.Host();
    var (_, events) = world.Raw();
    world.Frames();
    world.Clock.Advance(4);
    world.Frames();
    Assert.Null(events.Ended);
    world.Clock.Advance(2);
    world.Frames();
    Assert.Equal(SessionReason.TimedOut, events.Ended);
  }

  [Fact]
  public void OnlyAFewConnectionsMayWait()
  {
    using var world = NewWorld();
    world.Host();
    var raw = Enumerable.Range(0, 10).Select(_ => world.Raw().Events).ToArray();
    world.Frames();
    Assert.Equal(2, raw.Count(x => x.Ended == SessionReason.Full));
    Assert.Equal(8, raw.Count(x => x.Ended == null));
  }

#if !REAL_NETWORK // Everyone is on this computer there
  [Fact]
  public void OneComputerCannotKeepOthersOut()
  {
    using var world = NewWorld();
    var host = world.Host();
    var raw = Enumerable.Range(0, 20).Select(_ => world.Raw().Events).ToArray();
    world.Network.Links.ForEach(x => x.Source = "attacker");
    world.Frames();
    Assert.Equal(8, raw.Count(x => x.Ended == null));

    // Connects from somewhere else, while the attacker goes on
    var events = new RawEvents();
    var link = new TestLink(world.Network, events) { Source = "Ann" };
    link.Connect(host.Connector.Last!);
    link.Send(1, new PacketWriter().Start(PacketKind.Hello).Bytes("BJNT"u8).Byte(1).Text("game").Text("1").Text("Ann").Packet, Delivery.Reliable);
    for (var i = 0; i < 20; ++i)
      new TestLink(world.Network, new RawEvents()) { Source = "attacker" }.Connect(host.Connector.Last!);
    world.Frames();
    Assert.Null(events.Ended);
    Assert.Equal(["Host", "Ann"], host.Names);
  }
#endif

#if !STEAM_NETWORK // Everyone is someone else there
  [Fact]
  public void ManyWhoAreRefusedDoNotWait()
  {
    using var world = NewWorld();
    world.Host();
    var raw = Enumerable.Range(0, 20).Select(_ =>
    {
      var (link, events) = world.Raw();
      link.Send(1, new PacketWriter().Start(PacketKind.Hello).Bytes("BJNT"u8).Byte(99).Packet, Delivery.Reliable);
      world.Frames();
      return events;
    }).ToArray();
    Assert.Equal(8, raw.Count(x => x.Ended == null)); // Never answer the goodbye
    Assert.Equal(12, raw.Count(x => x.Ended == SessionReason.WrongVersion));
  }
#endif

  [Theory]
  [InlineData("A\u202Enn\u2066", "Ann")] // Turns around what comes after it
  [InlineData("A\u200Bn\u2028n\uFEFF", "Ann")]
  [InlineData("\u200D \u200C\u2003", "Player")]
  [InlineData("👩\u200D🚀", "👩\u200D🚀")]
  [InlineData("Żółć 漢字", "Żółć 漢字")]
  public void NamesCannotHideOrTurnText(string name, string clean) => Assert.Equal(clean, NetworkSession.CleanName(name));

  [Fact]
  public void AnotherProtocolVersionIsTold()
  {
    using var world = NewWorld();
    world.Host();
    var (link, events) = world.Raw();
    link.Send(1, [(byte)PacketKind.Hello, .. "BJNT"u8, 99, 1, 2, 3], Delivery.Reliable);
    world.Frames();
    Assert.Equal([(byte)PacketKind.Goodbye, (byte)SessionReason.WrongVersion], Assert.Single(events.Packets));
  }

  [Fact]
  public void AddressesSurviveBeingText()
  {
    Assert.True(NetworkAddress.TryParse(" udp:192.168.1.5:7777 ", out var address));
    Assert.Equal(new NetworkAddress("udp", "192.168.1.5:7777"), address);
    Assert.Equal("udp:192.168.1.5:7777", address.ToString());
    foreach (var text in new[] { null, "", "udp", "udp:", ":7777" })
      Assert.False(NetworkAddress.TryParse(text, out _));
  }
}
