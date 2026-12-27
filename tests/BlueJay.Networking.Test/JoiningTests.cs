using BlueJay.Networking.Connectors;
using BlueJay.Networking.Events;
using BlueJay.Networking.Internal;

namespace BlueJay.Networking.Test;

/// <summary>
/// Tests for starting and joining sessions, and every way that is refused
/// </summary>
public class JoiningTests
{
  [Fact]
  public void HostingPutsTheHostInTheSession()
  {
    using var world = new NetworkWorld();
    var game = world.Add("Ann");
    Assert.True(game.Peer.Host(new HostOptions { Name = "room" }));
    Assert.Equal(NetworkState.Starting, game.Peer.State);
    Assert.Null(game.Peer.Address);
    game.Frame();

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
    using var world = new NetworkWorld();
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
    using var world = new NetworkWorld();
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
    using var world = new NetworkWorld();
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
    using var world = new NetworkWorld();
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
    using var world = new NetworkWorld();
    var game = world.Add("Ann");
    Assert.True(game.Peer.Join(new NetworkAddress("memory", "nowhere")));
    game.Frame();
    Assert.Equal(SessionReason.NotFound, game.Got<PeerFailedEvent>().Reason);
  }

  [Fact]
  public void AHostThatNeverAnswersTimesOut()
  {
    using var world = new NetworkWorld();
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
    using var world = new NetworkWorld();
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
    var network = new MemoryNetwork();
    var first = new MemoryConnector(network, "first") { IsAvailable = false };
    var second = new MemoryConnector(network, "second");
    var third = new MemoryConnector(network, "third");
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
    using var world = new NetworkWorld();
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
    using var world = new NetworkWorld();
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
    using var world = new NetworkWorld();
    world.Host();
    var raw = Enumerable.Range(0, 10).Select(_ => world.Raw().Events).ToArray();
    world.Frames();
    Assert.Equal(2, raw.Count(x => x.Ended == SessionReason.Full));
    Assert.Equal(8, raw.Count(x => x.Ended == null));
  }

  [Fact]
  public void AnotherProtocolVersionIsTold()
  {
    using var world = new NetworkWorld();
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
