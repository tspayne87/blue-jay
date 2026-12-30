using BlueJay.Networking.Connectors;
using BlueJay.Networking.Events;
using BlueJay.Networking.Internal;

namespace BlueJay.Networking.Test;

/// <summary>
/// Tests for going on with another host
/// </summary>
public class HostChangeTests : NetworkTests
{
  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void TheNextPlayerTakesOver(bool vanishes)
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    var cat = world.Join("Cat");
    cat.Peer.SetReady(true);
    world.Frames();
    Clear(world);
    var before = bob.Peer.Players.ToArray();

    if (vanishes)
      world.Vanish(host);
    else
      host.Peer.Leave();
    world.Frames(10);

    Assert.Equal(NetworkState.Hosting, ann.Peer.State);
    Assert.True(ann.Peer.IsHost);
    foreach (var game in new[] { bob, cat })
    {
      Assert.Equal(NetworkState.Joined, game.Peer.State);
      Assert.False(game.Peer.IsHost);
    }
    foreach (var game in new[] { ann, bob, cat })
    {
      Assert.Equal([(1, "Ann", false), (2, "Bob", false), (3, "Cat", true)], game.Peer.Players.Select(x => (x.Id, x.Name, x.IsReady)));
      Assert.Same(game.Player("Ann"), game.Peer.HostPlayer);
      Assert.Equal([true, false, false], game.Peer.Players.Select(x => x.IsHost));
      Assert.Equal(ann.Peer.Address, game.Peer.Address);
      Assert.Collection(game.View.Events,
        x => Assert.Equal(("Host", vanishes ? SessionReason.TimedOut : SessionReason.Left), (((PlayerLeftEvent)x).Player.Name, ((PlayerLeftEvent)x).Reason)),
        x => Assert.Equal(("Host", "Ann"), (((HostChangedEvent)x).OldHost.Name, ((HostChangedEvent)x).NewHost.Name)));
    }
    Assert.Equal(before[1..], bob.Peer.Players); // The same objects
    if (!vanishes)
    {
      Assert.Equal(SessionReason.Left, Assert.IsType<PeerEndedEvent>(Assert.Single(host.View.Events)).Reason);
      Assert.True(host.Connector.Last!.Disposed);
    }

    // Everything works as before, with the new host's rights
    Clear(world);
    ann.Say(NetworkMessage.ToEveryone(new Decision(1)));
    bob.Say(NetworkMessage.ToHost(new Number(2)));
    cat.Say(NetworkMessage.ToEveryone(new Number(3)));
    cat.Say(NetworkMessage.To(cat.Player("Bob"), new Number(4)));
    world.Frames();
    Assert.All(new[] { ann, bob, cat }, x => Assert.Equal(1, x.Got<NetworkMessage<Decision>>().Data.Value));
    Assert.Equal([2, 3], ann.Numbers.Order());
    Assert.Equal([3, 4], bob.Numbers);
    Assert.Equal([3], cat.Numbers);

    // Nobody is given up on later
    world.Clock.Advance(30);
    world.Frames();
    Assert.Equal(["Ann", "Bob", "Cat"], ann.Names);
  }

  [Fact]
  public void LeavingLosesNothingAndKeepsTheOrder()
  {
    // Many different timings, with everyone talking all the time
    for (var seed = 0; seed < TestNetwork.Timings; ++seed)
    {
      var random = new Random(seed);
      using var world = NewWorld();
      var host = world.Host();
      var stay = new[] { world.Join("Ann"), world.Join("Bob"), world.Join("Cat") };
      var games = stay.Append(host).ToArray();
      var sent = games.ToDictionary(x => x, _ => new List<int>());
      var asked = new List<int>();
      var next = 0;
      var leaveAt = random.Next(5, 15);
      for (var step = 0; step < 60; ++step)
      {
        foreach (var game in games.OrderBy(_ => random.Next()))
        {
          for (var count = step < 40 && (game != host || step < leaveAt) ? random.Next(3) : 0; count > 0; --count)
            if (random.Next(4) == 0)
            {
              asked.Add(10_000 + next);
              game.SayNow(NetworkMessage.ToHost(new Number(10_000 + next++)));
            }
            else
            {
              sent[game].Add(next);
              game.SayNow(NetworkMessage.ToEveryone(new Number(next++)));
            }
          if (game == host && step == leaveAt)
            host.Peer.Leave();
          if (random.Next(3) > 0)
            game.Frame();
        }
        if (random.Next(3) > 0)
          world.Network.Step();
      }
      world.Frames(10);

      foreach (var game in stay)
      {
        var got = game.Numbers.Where(x => x < 10_000).ToArray();
        Assert.Equal(Enumerable.Order(sent.Values.SelectMany(x => x)), got.Order());
        foreach (var list in sent.Values)
          Assert.Equal(list, got.Where(list.Contains));
        // A player's own messages come right away, so two players agree on those of everyone else
        foreach (var other in stay.Where(x => x != game))
          Assert.Equal(Others(game, game, other), Others(other, game, other));
      }
      // Each request was handled once, by whoever was the host
      Assert.Equal(asked, games.SelectMany(x => x.Numbers).Where(x => x >= 10_000).Order());

      int[] Others(NetworkGame from, NetworkGame a, NetworkGame b)
        => from.Numbers.Where(x => x < 10_000 && !sent[a].Contains(x) && !sent[b].Contains(x)).ToArray();
    }
  }

  [Fact]
  public void MessagesAreHeldDuringTheChange()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    var cat = world.Join("Cat");
    world.Vanish(host);
    ann.Frame();
    bob.Frame();
    Assert.Equal(NetworkState.ChangingHost, ann.Peer.State);
    Assert.Equal(NetworkState.ChangingHost, bob.Peer.State);

    bob.SayNow(NetworkMessage.ToEveryone(new Number(1)));
    bob.SayNow(NetworkMessage.ToHost(new Number(2)));
    bob.SayNow(NetworkMessage.To(bob.Player("Cat"), new Number(3)));
    bob.SayNow(NetworkMessage.To(bob.Player("Host"), new Number(4)));
    bob.SayNow(NetworkMessage.ToEveryone(new Position([1])));
    ann.SayNow(NetworkMessage.ToEveryone(new Number(5)));
    ann.SayNow(NetworkMessage.ToHost(new Number(6)));
    ann.SayNow(NetworkMessage.To(ann.Player("Host"), new Number(7)));
    ann.SayNow(NetworkMessage.To(ann.Player("Bob"), new Number(8)));
    Assert.Equal([1], bob.Numbers);
    Assert.Equal([5], ann.Numbers);
    world.Frames();

    Assert.Equal([5, 6, 1, 2], ann.Numbers);
    Assert.Equal([1, 5, 8], bob.Numbers);
    Assert.Equal([5, 1, 3], cat.Numbers);
    Assert.Empty(ann.View.Events.OfType<NetworkMessage<Position>>());
    var changed = ann.View.Events.FindIndex(x => x is HostChangedEvent);
    Assert.True(changed < ann.View.Events.FindIndex(x => x is NetworkMessage<Number> { Data.Value: 6 }));
  }

  [Fact]
  public void AClientDoesNotHoldMoreThanItsLimitWhileTheHostChanges()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob", maxWaiting: 20_000);
    world.Vanish(host);
    ann.Frame();
    bob.Frame();
    Assert.Equal(NetworkState.ChangingHost, bob.Peer.State);

    // Far more than fits. Each message is about 1.8 KB, and Bob keeps at most 20 KB of them
    for (var i = 0; i < 30; ++i)
      bob.SayNow(NetworkMessage.ToHost(new Everything(true, 1, 2, 3, 4, 5, 6f, 7d, new string('x', 1800), "", default, default)));
    world.Frames(12);

    Assert.Equal(NetworkState.Hosting, ann.Peer.State);
    Assert.Equal(NetworkState.Joined, bob.Peer.State); // Not dropped
    // The rest were let go rather than piling up, so the new host is not flooded
    Assert.InRange(ann.View.Events.OfType<NetworkMessage<Everything>>().Count(), 1, 20);
  }

  [Fact]
  public void AMessageTheOldHostNeverTookGoesToTheNewOne()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    bob.Connector.Last!.Full.Add(1); // The connection is gone, but the link did not say so yet
    bob.SayNow(NetworkMessage.ToHost(new Number(1)));
    bob.Frame();
    Assert.Equal(NetworkState.Joined, bob.Peer.State);
    world.Vanish(host);
    world.Frames();
    Assert.Equal([1], ann.Numbers);
  }

  [Fact]
  public void WhatTheNewHostDecidesReachesThoseWhoComeBackLater()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    var cat = world.Join("Cat");
    ann.View.OnEvent = evt =>
    {
      if (evt is HostChangedEvent)
        ann.SayNow(NetworkMessage.ToEveryone(new Decision(7)));
    };
    world.Vanish(host);
    world.Games.Remove(cat); // Slow
    world.Frames();
    Assert.Equal(7, bob.Got<NetworkMessage<Decision>>().Data.Value);
    bob.Peer.SetReady(true);
    world.Clock.Advance(8);
    world.Frames();
    world.Games.Add(cat);
    world.Frames();
    Assert.Equal(7, cat.Got<NetworkMessage<Decision>>().Data.Value);
    Assert.True(cat.Player("Bob").IsReady);
    Assert.True(cat.View.Events.FindIndex(x => x is HostChangedEvent) < cat.View.Events.FindIndex(x => x is NetworkMessage<Decision>));
  }

  [Theory]
  [InlineData(1)]
  [InlineData(2)]
  [InlineData(3)]
  public void ReadyCanChangeDuringTheChange(int frames)
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    world.Vanish(host);
    world.Frames(frames);
    Assert.True(ann.Peer.SetReady(true));
    Assert.True(bob.Peer.SetReady(true));
    world.Frames();
    foreach (var game in new[] { ann, bob })
      Assert.All(game.Peer.Players, x => Assert.True(x.IsReady));
  }

  [Fact]
  public void WhenTheNextHostIsGoneTooTheSessionEnds()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    var cat = world.Join("Cat");
    world.Vanish(host);
    world.Vanish(ann);
    world.Frames();
    world.Clock.Advance(9);
    world.Frames();
    Assert.Equal(NetworkState.ChangingHost, bob.Peer.State);
    world.Clock.Advance(2);
    world.Frames();
    foreach (var game in new[] { bob, cat })
    {
      Assert.Equal(SessionReason.HostLeft, game.Got<PeerEndedEvent>().Reason);
      Assert.Equal(NetworkState.Offline, game.Peer.State);
      Assert.True(game.Connector.Last!.Disposed);
    }
  }

  [Fact]
  public void OnePlayerCutOffIsNotAHostChange()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    bob.Connector.Last!.CutOff();
    bob.Connector.Last.IsCutOff = false; // Can reach the others again, but Ann is not the host
    world.Frames();
    Assert.Equal(["Host", "Ann"], host.Names);
    Assert.Equal(["Host", "Ann"], ann.Names);
    Assert.Equal(NetworkState.ChangingHost, bob.Peer.State);
    Assert.True(bob.Connector.Last.Attempts > 1);
    world.Clock.Advance(11);
    world.Frames();
    Assert.Equal(SessionReason.HostLeft, bob.Got<PeerEndedEvent>().Reason);
    Assert.Equal(NetworkState.Hosting, host.Peer.State);
    Assert.Equal(NetworkState.Joined, ann.Peer.State);
  }

  [Fact]
  public void TheNextHostCutOffEndsAloneAndAnotherIsNext()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    var cat = world.Join("Cat");
    ann.Connector.Last!.CutOff();
    world.Frames();
    Assert.Equal(NetworkState.Hosting, ann.Peer.State);
    Assert.Equal(["Host", "Bob", "Cat"], cat.Names);
    world.Clock.Advance(11);
    world.Frames();
    Assert.Equal(SessionReason.TimedOut, ann.Got<PeerEndedEvent>().Reason);

    host.Peer.Leave();
    world.Frames(10);
    Assert.True(bob.Peer.IsHost);
    Assert.Equal(["Bob", "Cat"], cat.Names);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void TheLastPlayerBecomesTheHost(bool vanishes)
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    if (vanishes)
      world.Vanish(host);
    else
      host.Peer.Leave();
    world.Frames();
    world.Clock.Advance(30);
    world.Frames();
    Assert.Equal(NetworkState.Hosting, ann.Peer.State);
    Assert.Equal(["Ann"], ann.Names);
    var bob = world.Join("Bob", ann.Peer.Address);
    Assert.Equal(["Ann", "Bob"], bob.Names);
  }

  [Fact]
  public void NewPlayersGetNewIdsAndTheOldLimits()
  {
    using var world = NewWorld();
    var host = world.Host(maxPlayers: 3);
    var ann = world.Join("Ann");
    world.Join("Bob").Peer.Leave();
    world.Frames();
    var cat = world.Join("Cat");
    host.Peer.SetJoinable(false);
    world.Frames();
    Assert.False(cat.Peer.IsJoinable);
    host.Peer.Leave();
    world.Frames();
    Assert.Equal([1, 3], ann.Peer.Players.Select(x => x.Id)); // Cat came back although nobody can join
    Assert.False(ann.Peer.IsJoinable);
    Assert.False(ann.Connector.Last!.Joinable);

    Assert.Equal(SessionReason.NotJoinable, Refused("Dan"));
    Assert.True(ann.Peer.SetJoinable(true));
    var eve = world.Join("Eve", ann.Peer.Address);
    Assert.Equal(4, eve.Peer.LocalPlayer.Id);
    Assert.Equal(["Ann", "Cat", "Eve"], cat.Names);
    Assert.Equal(SessionReason.Full, Refused("Fay"));

    SessionReason Refused(string name)
    {
      var game = world.Add(name);
      game.Peer.Join(ann.Peer.Address!.Value);
      world.Frames();
      return game.Got<PeerFailedEvent>().Reason;
    }
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void TheHostCanChangeAgain(bool vanishes)
  {
    using var world = NewWorld();
    var games = new List<NetworkGame> { world.Host(), world.Join("Ann"), world.Join("Bob"), world.Join("Cat") };
    while (games.Count > 1)
    {
      Clear(world);
      if (vanishes)
        world.Vanish(games[0]);
      else
        games[0].Peer.Leave();
      games.RemoveAt(0);
      world.Frames(10);
      Assert.True(games[0].Peer.IsHost);
      Assert.All(games, x => Assert.Equal(games.Select(y => y.Peer.PlayerName), x.Names));
      Assert.All(games, x => Assert.Equal(games[0].Peer.PlayerName, x.Got<HostChangedEvent>().NewHost.Name));
    }
  }

  [Fact]
  public void AHostWhoLeavesBeforeTheOthersAreBackStillHandsOver()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    var cat = world.Join("Cat");
    ann.View.OnEvent = evt =>
    {
      if (evt is HostChangedEvent)
        ann.Peer.Leave();
    };
    host.Peer.Leave();
    world.Frames(20);
    Assert.Equal(NetworkState.Offline, ann.Peer.State);
    Assert.Equal(["Bob", "Cat"], cat.Names);
    Assert.True(bob.Peer.IsHost);
    Assert.Equal(2, cat.View.Events.OfType<HostChangedEvent>().Count());
  }

  [Fact]
  public void AStrangerCannotTakeAPlayersPlace()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    world.Vanish(host);
    world.Games.Remove(bob); // Slow
#if STEAM_NETWORK
    // A stranger only finds the new host once it has the lobby, and Bob is too slow to pass it on
    world.Network.Steam.Lobbies.Values.Single().Owner = world.Network.Steam.Users[1].Client.UserId;
#endif
    world.Frames();

    var stranger = Rejoin(new byte[16]);
    Assert.Equal((byte)SessionReason.NotAllowed, Assert.Single(stranger.Packets)[1]);
    Assert.Equal((byte)PacketKind.Goodbye, stranger.Packets[0][0]);

    world.Games.Add(bob);
    world.Frames();
    Assert.Equal(NetworkState.Joined, bob.Peer.State);
    ann.Say(NetworkMessage.ToEveryone(new Number(1)));
    world.Frames();
    Assert.Equal([1], bob.Numbers);

    // Not once the player is back either
    stranger = Rejoin(new byte[16]);
    Assert.Equal((byte)SessionReason.NotAllowed, Assert.Single(stranger.Packets)[1]);
    Assert.Equal(["Ann", "Bob"], ann.Names);

    RawEvents Rejoin(byte[] token)
    {
      var events = new RawEvents();
      var link = new TestConnector(world.Network).Join(ann.Peer.Address!.Value.Value, events)!;
      link.Send(1, new PacketWriter().Start(PacketKind.Rejoin).Number(2).Bytes(token).Flag(false).Packet, Delivery.Reliable);
      world.Frames();
      return events;
    }
  }

  [Fact]
  public void AHostCannotFillTheNextHostsMemory()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    var link = host.Connector.Last!;
    world.Games.Remove(host); // From here on it only does what the test does
    link.Send(1, [(byte)PacketKind.HostLeaving], Delivery.Reliable);
    var request = new byte[50_000];
    new byte[] { (byte)PacketKind.Request, 2, 0, 1, 0 }.CopyTo(request, 0);
    var sent = 0;
    for (; sent < 200 && ann.Peer.State != NetworkState.Offline; ++sent)
    {
      link.Send(1, request, Delivery.Reliable);
      world.Frames(2);
    }
    Assert.InRange(sent, 10, 100); // 100 KB, and one large message for each of the 8 players
    Assert.Equal(SessionReason.Error, ann.Got<PeerEndedEvent>().Reason);
    Assert.Equal(NetworkState.Joined, bob.Peer.State);
  }

  [Fact]
  public void AHostThatOnlySaysItLeavesIsLeft()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    world.Games.Remove(host);
    foreach (var connection in new[] { 1, 2 })
      host.Connector.Last!.Send(connection, [(byte)PacketKind.HostLeaving], Delivery.Reliable);
    world.Frames();
    Assert.Equal(NetworkState.ChangingHost, ann.Peer.State);
    world.Clock.Advance(11);
    world.Frames(12);
    Assert.Equal(NetworkState.Hosting, ann.Peer.State);
    Assert.Equal(["Ann", "Bob"], bob.Names);
  }

  [Fact]
  public void OnePlayersFloodDoesNotTakeTheOthersRequests()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    var eve = world.Join("Eve");
    world.Games.Remove(eve);
    host.Peer.Leave();
    bob.Say(NetworkMessage.ToHost(new Number(7)));
    for (var i = 0; i < 40; ++i)
    {
      var request = new byte[1000];
      new byte[] { (byte)PacketKind.ToHost, 1, 0 }.CopyTo(request, 0);
      eve.Connector.Last!.Send(1, request, Delivery.Reliable);
    }
    world.Frames(12);
    world.Clock.Advance(1.1);
    world.Frames(12);
    Assert.Equal(NetworkState.Hosting, ann.Peer.State);
    Assert.Equal([7], ann.Numbers);
    Assert.Equal(["Ann", "Bob"], bob.Names); // Eve sent more than her part
  }

  [Fact]
  public void TheSessionCanEndWithTheHost()
  {
    using var world = NewWorld();
    var host = world.Host(keep: false);
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    host.Peer.Leave();
    world.Frames();
    foreach (var game in new[] { ann, bob })
    {
      Assert.Equal(SessionReason.HostLeft, Assert.IsType<PeerEndedEvent>(Assert.Single(game.View.Events)).Reason);
      Assert.Equal(NetworkState.Offline, game.Peer.State);
    }
  }

  [Fact]
  public void AFrozenPlayerDoesNotHoldUpTheChange()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    world.Games.Remove(bob);
    host.Peer.Leave();
    world.Frames();
    Assert.Equal(NetworkState.ChangingHost, ann.Peer.State); // Still waiting for Bob
    world.Clock.Advance(1.1);
    world.Frames();
    Assert.Equal(NetworkState.Hosting, ann.Peer.State);
    Assert.Equal(["Ann", "Bob"], ann.Names);
    world.Clock.Advance(1);
    world.Frames();
    Assert.True(host.Connector.Last!.Disposed);

    // Another player has to come back, or it could be Ann who is cut off
    var cat = world.Join("Cat", ann.Peer.Address);
    world.Clock.Advance(10);
    world.Frames();
    Assert.Equal(SessionReason.TimedOut, ann.Got<PlayerLeftEvent>().Reason);
    Assert.Equal(["Ann", "Cat"], cat.Names);
  }

#if !REAL_NETWORK // Takes away chosen packets
  [Theory]
  [InlineData(0)]
  [InlineData(1)]
  public void SomeoneTheNextHostDoesNotKnowIsNotLetIn(int packetsAnnGets)
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    var eve = world.Add("Eve");
    eve.Peer.Join(NetworkWorld.Room);
    while (host.Names.Length < 4)
    {
      eve.Frame();
      world.Network.Step();
      host.Frame();
    }

    // The host crashes while Ann is told about Eve, before her token arrives
    var toAnn = host.Connector.Last!.Ends[1].OnItsWay;
    var keep = toAnn.Take(packetsAnnGets).ToArray();
    Assert.True(toAnn.Count > keep.Length);
    toAnn.Clear();
    foreach (var packet in keep)
      toAnn.Enqueue(packet);
    world.Network.Step();
    ann.Frame();
    Assert.Equal(3 + packetsAnnGets, ann.Names.Length);
    world.Vanish(host);
    world.Frames(10);
    Assert.Equal(SessionReason.HostLeft, eve.Got<PeerEndedEvent>().Reason);
    world.Clock.Advance(11);
    world.Frames();
    foreach (var game in new[] { ann, bob })
      Assert.Equal(["Ann", "Bob"], game.Names);
    var fay = world.Join("Fay", ann.Peer.Address);
    Assert.True(fay.Peer.LocalPlayer.Id > 3); // Eve's id is known to Bob
  }

#endif
  [Fact]
  public void OnlySomeoneWhoCanBeReachedIsNext()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Add("Ann");
    ann.Peer.Join(NetworkWorld.Room);
    ann.Connector.Last!.CanHost = false;
    world.Frames();
    var bob = world.Join("Bob");
    host.Peer.Leave();
    world.Frames(10);
    Assert.True(bob.Peer.IsHost);
    Assert.Equal(["Ann", "Bob"], ann.Names);

    // Nobody is left who can
    bob.Peer.Leave();
    world.Frames(10);
    Assert.Equal(SessionReason.HostLeft, ann.Got<PeerEndedEvent>().Reason);
  }

  [Fact]
  public void ANextHostThatFailsEndsTheSession()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    ann.Connector.Last!.CanHost = false;
    host.Peer.Leave();
    world.Frames();
    Assert.Equal(SessionReason.HostLeft, ann.Got<PeerEndedEvent>().Reason);
  }

  [Fact]
  public void SomeoneWhoMissesTooMuchIsOut()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann", maxWaiting: 2000);
    var bob = world.Join("Bob");
    var cat = world.Join("Cat");
    world.Vanish(host);
    world.Games.Remove(cat);
    world.Frames();
    for (var i = 0; i < 400; ++i)
    {
      ann.Say(NetworkMessage.ToEveryone(new Number(i)));
      if (i % 10 == 9)
        world.Frames(1);
    }
    world.Frames();
    Assert.Equal(["Ann", "Bob"], bob.Names);
    Assert.Equal(400, bob.Numbers.Length);
  }

  [Fact]
  public void TheNewHostCanKickSomeoneWhoIsNotBackYet()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    var cat = world.Join("Cat");
    world.Vanish(host);
    world.Games.Remove(bob);
    world.Frames();
    Assert.True(ann.Peer.Kick(ann.Player("Bob")));
    world.Games.Add(bob);
    world.Frames();
    Assert.Equal(["Ann", "Cat"], cat.Names);
    Assert.Equal(SessionReason.HostLeft, bob.Got<PeerEndedEvent>().Reason);
  }

  [Fact]
  public void StartingAnotherSessionLetsTheOldOneGoOn()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    host.Peer.Leave();
    Assert.True(host.Peer.Host(new HostOptions { Name = "other" }));
    world.Frames(10);
    Assert.Equal(NetworkState.Hosting, host.Peer.State);
    Assert.Equal(["Host"], host.Names);
    Assert.Equal(["Ann", "Bob"], bob.Names);
    Assert.True(ann.Peer.IsHost);
  }

  [Fact]
  public void AHostWhoLeftHearsNothingMoreWhileHandingOver()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    bob.SayNow(NetworkMessage.ToEveryone(new Number(1)));
    host.Peer.Leave();
    world.Frames(10);
    Assert.Equal([1], ann.Numbers); // Passed on by the host
    Assert.IsType<PeerEndedEvent>(Assert.Single(host.View.Events));
  }

  [Fact]
  public void AConnectorFailingDuringTheHandoverIsNotTheGamesProblem()
  {
    using var world = NewWorld();
    var host = world.Host();
    world.Join("Ann");
    host.Peer.Leave();
    host.Connector.Last!.Events.Failed(SessionReason.Error);
    world.Frames();
    Assert.IsType<PeerEndedEvent>(Assert.Single(host.View.Events));
  }

  [Fact]
  public void ClosingTheGameHandsOver()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    bob.SayNow(NetworkMessage.ToEveryone(new Number(1)));
    var link = host.Connector.Last!;
    world.Games.Remove(host);
    var closing = new Thread(host.Root.Dispose);
    closing.Start();
    var clock = System.Diagnostics.Stopwatch.StartNew();
    while (closing.IsAlive && clock.ElapsedMilliseconds < 5000)
    {
      world.Frames(1);
      Thread.Sleep(1);
    }
    Assert.True(closing.Join(0));
    Assert.True(link.Disposed);
    world.Frames(10);
    Assert.Equal([1], ann.Numbers);
    Assert.True(ann.Peer.IsHost);
    Assert.Equal(["Ann", "Bob"], bob.Names);
  }

  [Fact]
  public void TheNameForTheNextSessionSurvivesTheEnd()
  {
    using var world = NewWorld();
    var host = world.Host(keep: false);
    var ann = world.Join("Ann");
    ann.Peer.PlayerName = "Anna";
    Assert.Equal("Ann", ann.Peer.LocalPlayer.Name);
    host.Peer.Leave();
    world.Frames();
    Assert.Equal("Anna", ann.Peer.LocalPlayer.Name);
  }

  private static void Clear(NetworkWorld world)
  {
    foreach (var game in world.Games)
      game.View.Events.Clear();
  }
}
