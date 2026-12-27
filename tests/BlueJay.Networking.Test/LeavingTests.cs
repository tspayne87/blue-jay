using BlueJay.Networking.Events;

namespace BlueJay.Networking.Test;

/// <summary>
/// Tests for the ways a session, or one player's part in it, ends
/// </summary>
public class LeavingTests
{
  [Fact]
  public void EveryoneHearsWhoLeft()
  {
    using var world = new NetworkWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    ann.Peer.Leave();
    Assert.Equal(NetworkState.Offline, ann.Peer.State);
    Assert.Same(ann.Peer.LocalPlayer, Assert.Single(ann.Peer.Players));
    Assert.True(ann.Peer.IsHost);
    world.Frames();

    Assert.Equal(SessionReason.Left, ann.Got<PeerEndedEvent>().Reason);
    foreach (var game in new[] { host, bob })
    {
      Assert.Equal(["Host", "Bob"], game.Names);
      Assert.Equal(("Ann", SessionReason.Left), (game.Got<PlayerLeftEvent>().Player.Name, game.Got<PlayerLeftEvent>().Reason));
    }
    Assert.True(ann.Connector.Last!.Disposed);
  }

  [Fact]
  public void TheHostCanEndItForEveryoneAfterTheLastMessage()
  {
    using var world = new NetworkWorld();
    var host = world.Host(keep: false);
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    host.SayNow(NetworkMessage.ToEveryone(new Number(1)));
    host.Peer.Leave();
    world.Frames();

    foreach (var game in new[] { ann, bob })
    {
      Assert.Equal([1], game.Numbers);
      Assert.Equal(SessionReason.HostLeft, game.Got<PeerEndedEvent>().Reason);
      Assert.Equal(2, game.View.Events.Count); // No player left event for each player
      Assert.Equal(NetworkState.Offline, game.Peer.State);
    }
    Assert.Equal(SessionReason.Left, host.Got<PeerEndedEvent>().Reason);
    Assert.True(host.Connector.Last!.Disposed);
    Assert.Empty(world.Network.Hosts);
  }

  [Fact]
  public void KickedPlayersGetEarlierMessagesFirst()
  {
    using var world = new NetworkWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    var player = host.Player("Ann");
    Assert.False(bob.Peer.Kick(bob.Player("Ann")));
    Assert.False(host.Peer.Kick(host.Peer.LocalPlayer));

    host.SayNow(NetworkMessage.To(player, new Number(1)));
    Assert.True(host.Peer.Kick(player));
    Assert.False(host.Peer.Kick(player));
    host.SayNow(NetworkMessage.To(player, new Number(2)));
    Assert.Equal(["Host", "Bob"], host.Names);
    ann.SayNow(NetworkMessage.ToHost(new Number(3))); // Still thinks it is in the session
    world.Frames();

    Assert.Equal([1], ann.Numbers);
    Assert.Equal(SessionReason.Kicked, ann.Got<PeerEndedEvent>().Reason);
    Assert.Equal(SessionReason.Kicked, host.Got<PlayerLeftEvent>().Reason);
    Assert.Equal(SessionReason.Kicked, bob.Got<PlayerLeftEvent>().Reason);
    Assert.Empty(host.Numbers);
    Assert.Empty(bob.Numbers);
  }

  [Fact]
  public void PlayersCanBeKickedInALoop()
  {
    using var world = new NetworkWorld();
    var host = world.Host();
    world.Join("Ann");
    world.Join("Bob");
    foreach (var player in host.Peer.Players)
      host.Peer.Kick(player);
    Assert.Equal(["Host"], host.Names);
  }

  [Fact]
  public void SomeoneWhoIgnoresAGoodbyeIsClosed()
  {
    using var world = new NetworkWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    host.Peer.Kick(host.Player("Ann"));
    var end = host.Connector.Last!.Ends[1];
    world.Games.Remove(ann); // Frozen
    world.Frames();
    Assert.True(end.Open);
    world.Clock.Advance(2);
    world.Frames();
    Assert.False(end.Open);
  }

  [Fact]
  public void LosingAConnectionHasItsOwnReason()
  {
    using var world = new NetworkWorld();
    var host = world.Host(keep: false);
    var ann = world.Join("Ann");
    host.Connector.Last!.Lose(SessionReason.TimedOut);
    ann.Connector.Last!.Lose(SessionReason.TimedOut);
    world.Frames();
    Assert.Equal(SessionReason.TimedOut, host.Got<PlayerLeftEvent>().Reason);
    Assert.Equal(SessionReason.TimedOut, ann.Got<PeerEndedEvent>().Reason);
  }

  [Fact]
  public void AConnectorThatStopsEndsTheSession()
  {
    using var world = new NetworkWorld();
    var host = world.Host();
    host.Connector.Last!.Events.Failed(SessionReason.Unavailable);
    host.Frame();
    Assert.Equal(SessionReason.Unavailable, host.Got<PeerEndedEvent>().Reason);
    Assert.Equal(NetworkState.Offline, host.Peer.State);
  }

  [Fact]
  public void LeavingDropsWhatWasWaiting()
  {
    using var world = new NetworkWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    for (byte i = 1; i <= 3; ++i)
      host.SayNow(NetworkMessage.ToEveryone(new Number(i)));
    ann.View.OnEvent = evt =>
    {
      if (evt is NetworkMessage<Number>)
        ann.Peer.Leave();
    };
    world.Frames();
    Assert.Equal([1], ann.Numbers);
    Assert.IsType<PeerEndedEvent>(ann.View.Events[^1]);
    Assert.Equal(2, ann.View.Events.Count);
  }

  [Fact]
  public void NothingFromTheSessionComesAfterLeaving()
  {
    using var world = new NetworkWorld();
    var host = world.Host();
    world.Join("Ann");
    host.Peer.SetReady(true);
    host.Peer.Kick(host.Player("Ann"));
    host.Peer.Leave();
    world.Frames();
    Assert.IsType<PeerEndedEvent>(Assert.Single(host.View.Events));
  }

  [Fact]
  public void LeavingWhileJoiningStopsIt()
  {
    using var world = new NetworkWorld();
    var host = world.Host();
    var ann = world.Add("Ann");
    ann.Peer.Join(NetworkWorld.Room);
    ann.Frame();
    ann.Peer.Leave();
    world.Frames();
    Assert.Equal(SessionReason.Left, ann.Got<PeerEndedEvent>().Reason);
    Assert.Single(ann.View.Events);
    Assert.Equal(["Host"], host.Names);
  }

  [Fact]
  public void AnotherSessionCanStartRightAfterLeaving()
  {
    using var world = new NetworkWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    ann.Peer.Leave();
    var old = ann.Connector.Last!;
    Assert.True(ann.Peer.Join(NetworkWorld.Room));
    Assert.True(old.Disposed);
    world.Frames();
    Assert.Equal(["Host", "Ann"], host.Names);
    Assert.Equal(2, ann.Peer.LocalPlayer.Id);
    Assert.Collection(ann.View.Events, x => Assert.IsType<PeerEndedEvent>(x), x => Assert.IsType<PeerStartedEvent>(x));
  }

  [Fact]
  public void ClosingTheGameWaitsForTheLastMessages()
  {
    using var world = new NetworkWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    ann.SayNow(NetworkMessage.ToEveryone(new Number(1)));

    // The rest of the world goes on while the game is closing
    var closing = new Thread(ann.Root.Dispose);
    world.Games.Remove(ann);
    var session = ann.Peer;
    closing.Start();
    var clock = System.Diagnostics.Stopwatch.StartNew();
    while (session.State != NetworkState.Offline && clock.ElapsedMilliseconds < 5000)
      Thread.Sleep(1);
    while (host.Names.Length > 1 && clock.ElapsedMilliseconds < 5000)
      world.Frames(1);
    world.Frames(1);
    Assert.True(closing.Join(5000));

    Assert.Equal([1], host.Numbers);
    Assert.Equal(SessionReason.Left, host.Got<PlayerLeftEvent>().Reason);
  }

  [Fact]
  public void ClosingTheGameDoesNotWaitForever()
  {
    var world = new NetworkWorld();
    world.Host();
    var ann = world.Join("Ann");
    var clock = System.Diagnostics.Stopwatch.StartNew();
    ann.Root.Dispose(); // The host is frozen
    Assert.InRange(clock.ElapsedMilliseconds, 900, 4000);
    Assert.True(ann.Connector.Last!.Disposed);
  }
}
