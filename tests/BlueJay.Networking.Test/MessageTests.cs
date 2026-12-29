using BlueJay.Networking.Events;
using BlueJay.Networking.Internal;
using Microsoft.Xna.Framework;

namespace BlueJay.Networking.Test;

/// <summary>
/// Tests for messages: who gets them, in what order, and in which view
/// </summary>
public class MessageTests : NetworkTests
{
  /// <summary>
  /// Every way to send, from the host and from a client, and who has to get it
  /// </summary>
  [Theory]
  [InlineData("Host", "everyone", "Host,Ann,Bob")]
  [InlineData("Host", "host", "Host")]
  [InlineData("Host", "Host", "Host")]
  [InlineData("Host", "Bob", "Bob")]
  [InlineData("Ann", "everyone", "Host,Ann,Bob")]
  [InlineData("Ann", "host", "Host")]
  [InlineData("Ann", "Host", "Host")]
  [InlineData("Ann", "Ann", "Ann")]
  [InlineData("Ann", "Bob", "Bob")]
  public void MessagesReachExactlyWhoTheyAreFor(string from, string to, string expected)
  {
    using var world = NewWorld();
    world.Host();
    world.Join("Ann");
    world.Join("Bob");
    var sender = world.Games.Single(x => x.Peer.LocalPlayer.Name == from);
    sender.Say(to switch
    {
      "everyone" => NetworkMessage.ToEveryone(new Number(7)),
      "host" => NetworkMessage.ToHost(new Number(7)),
      _ => NetworkMessage.To(sender.Player(to), new Number(7))
    });
    world.Frames();

    Assert.Equal(expected, string.Join(',', world.Games.Where(x => x.Numbers.Length > 0).Select(x => x.Peer.LocalPlayer.Name)));
    foreach (var game in world.Games.Where(x => x.Numbers.Length > 0))
    {
      Assert.Equal([7], game.Numbers);
      Assert.Same(game.Player(from), game.Got<NetworkMessage<Number>>().Sender); // This game's own object for the player
    }
  }

  [Theory]
  [InlineData("everyone")]
  [InlineData("host")]
  [InlineData("self")]
  public void WithoutASessionEverythingIsHandledHere(string to)
  {
    using var world = NewWorld();
    var game = world.Add("Ann");
    Assert.True(game.Peer.IsHost);
    Assert.Same(game.Peer.LocalPlayer, game.Peer.HostPlayer);
    game.Say(to switch
    {
      "everyone" => NetworkMessage.ToEveryone(new Decision(7)),
      "host" => NetworkMessage.ToHost(new Decision(7)),
      _ => NetworkMessage.To(game.Peer.LocalPlayer, new Decision(7))
    });
    game.Frame();
    var message = game.Got<NetworkMessage<Decision>>();
    Assert.Equal((7, "Ann", 0), (message.Data.Value, message.Sender.Name, message.Sender.Id));
    Assert.Equal(["Ann"], game.Names);
  }

  [Fact]
  public void OnlyTheHostCanSendHostOnlyMessages()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    host.Say(NetworkMessage.ToEveryone(new Decision(1)));
    host.Say(NetworkMessage.To(host.Player("Ann"), new Decision(2)));
    ann.Say(NetworkMessage.ToEveryone(new Decision(3)));
    ann.Say(NetworkMessage.ToHost(new Decision(4)));
    world.Frames();

    int[] Decisions(NetworkGame game) => game.View.Events.OfType<NetworkMessage<Decision>>().Select(x => x.Data.Value).ToArray();
    Assert.Equal([1], Decisions(host));
    Assert.Equal([1, 2], Decisions(ann));
    Assert.Equal([1], Decisions(bob));
    Assert.Equal(2, ann.View.Events.OfType<NetworkErrorEvent>().Count());
    Assert.Empty(host.View.Events.OfType<NetworkErrorEvent>()); // Stopped before it was sent
  }

  [Fact]
  public void ARequestIsAnsweredByTheHost()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    host.View.OnEvent = evt =>
    {
      if (evt is NetworkMessage<Number> request)
        host.Say(request.Data.Value > 0
          ? NetworkMessage.ToEveryone(new Decision(request.Data.Value))
          : NetworkMessage.To(request.Sender, new Decision(-1)));
    };
    ann.Say(NetworkMessage.ToHost(new Number(5)));
    ann.Say(NetworkMessage.ToHost(new Number(0)));
    world.Frames(10);
    Assert.Equal([5, -1], ann.View.Events.OfType<NetworkMessage<Decision>>().Select(x => x.Data.Value));
    Assert.Equal(5, host.Got<NetworkMessage<Decision>>().Data.Value);
    Assert.Empty(ann.Numbers);
  }

  [Fact]
  public void EverythingWrittenIsRead()
  {
    using var world = NewWorld();
    world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    var sent = new Everything(true, 200, -30_000, 60_000, int.MinValue, long.MaxValue, 1.5f, Math.PI, "", "Grüße 😀",
      new Vector2(-1, float.MaxValue), new Color(1, 2, 3, 4));
    ann.Say(NetworkMessage.ToEveryone(sent));
    ann.Say(NetworkMessage.ToEveryone(new Nothing()));
    ann.Say(NetworkMessage.ToEveryone(new Position([1, 2, 3])));
    world.Frames();
    Assert.Equal(sent, bob.Got<NetworkMessage<Everything>>().Data);
    bob.Got<NetworkMessage<Nothing>>();

    world.AgainWhenLost(() => ann.Say(NetworkMessage.ToEveryone(new Position([1, 2, 3]))),
      () => bob.View.Events.OfType<NetworkMessage<Position>>().Any());
    Assert.Equal([1, 2, 3], bob.Got<NetworkMessage<Position>>().Data.Bytes);
  }

  [Fact]
  public void EveryoneSeesTheHostsOrder()
  {
    using var world = NewWorld();
    var host = world.Host();
    var watcher = world.Join("Watcher");
    var senders = new[] { host, world.Join("Ann"), world.Join("Bob") };
    var random = new Random(5);
    for (var i = 0; i < 300; ++i)
    {
      senders[random.Next(3)].Say(NetworkMessage.ToEveryone(new Number(i)));
      if (random.Next(3) == 0)
        world.Games[random.Next(4)].Frame(); // Not everyone runs at the same speed
      if (random.Next(4) == 0)
        world.Network.Step();
    }
    world.Frames();
    Assert.Equal(300, host.Numbers.Length);
    Assert.NotEqual(Enumerable.Range(0, 300), host.Numbers); // Or this would not test much
    Assert.Equal(host.Numbers, watcher.Numbers);
  }

  [Fact]
  public void TheLastMessagesComeBeforeTheSenderLeaves()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    ann.View.OnEvent = evt =>
    {
      if (evt is NetworkMessage<Number> { Data.Value: 50 })
        ann.Peer.Leave();
    };
    for (var i = 1; i <= 50; ++i)
      ann.Say(NetworkMessage.ToEveryone(new Number(i)));
    world.Frames();

    foreach (var game in new[] { host, bob })
    {
      Assert.Equal(Enumerable.Range(1, 50), game.Numbers);
      Assert.Equal(("Ann", SessionReason.Left), (game.Got<PlayerLeftEvent>().Player.Name, game.Got<PlayerLeftEvent>().Reason));
      Assert.IsType<PlayerLeftEvent>(game.View.Events[^1]);
    }
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void SomeoneJoiningLateGetsTheStateBeforeAnyChange(bool joinArrivesFirst)
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var total = 10;
    host.View.OnEvent = evt =>
    {
      if (evt is PlayerJoinedEvent joined)
        host.View.Queue.DispatchEventNow(NetworkMessage.To(joined.Player, new Decision(total)));
      if (evt is NetworkMessage<Number> change)
        total += change.Data.Value;
    };

    // Changes from the host and from Ann, all around the moment Bob joins
    var bob = world.Add("Bob");
    var seen = 0;
    bob.View.OnEvent = evt => seen = evt switch
    {
      NetworkMessage<Decision> state => state.Data.Value,
      NetworkMessage<Number> change => seen + change.Data.Value,
      _ => seen
    };
    for (var i = 0; i < 12; ++i)
    {
      host.Say(NetworkMessage.ToEveryone(new Number(1)));
      ann.Say(NetworkMessage.ToEveryone(new Number(100)));
      if (i == 3)
      {
        bob.Peer.Join(NetworkWorld.Room);
        if (joinArrivesFirst) // Before what Ann sends in the same frame
          world.Network.Links.Reverse();
      }
      world.Frames(1);
    }
    world.Frames();
    Assert.Equal(10 + 12 + 1200, total);
    Assert.Equal(total, seen);
    Assert.InRange(bob.Numbers.Length, 1, 23);
  }

  [Fact]
  public void MessagesThatCannotBeSentAreReported()
  {
    using var world = NewWorld();
    var host = world.Host();
    world.Join("Ann");
    host.Say(NetworkMessage.ToEveryone(new Position(new byte[NetworkLimits.MaxUnreliableSize]))); // Its length makes it too large
    world.Frames();
    Assert.Contains("1028", host.Got<NetworkErrorEvent>().Exception.Message);
    Assert.Single(host.View.Events); // Not handled here either, or the games would differ

    var ann = world.Games[1];
    void Send() => host.Say(NetworkMessage.ToEveryone(new Position(new byte[NetworkLimits.MaxUnreliableSize - 4])));
    Send();
    world.Frames();
    world.AgainWhenLost(Send, () => ann.View.Events.OfType<NetworkMessage<Position>>().Any());
    Assert.Single(ann.View.Events.OfType<NetworkMessage<Position>>());

    var bob = world.Add("Bob");
    bob.Peer.Join(new NetworkAddress("memory", "silent"));
    Assert.False(bob.Peer.IsHost);
    bob.Say(NetworkMessage.ToHost(new Number(1)));
    bob.Frame();
    bob.Frame();
    bob.Got<NetworkErrorEvent>();
    Assert.Empty(bob.Numbers);
  }

  [Fact]
  public void UnregisteredMessagesStayHere()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    host.Say(NetworkMessage.ToEveryone(new Forgotten()));
    world.Frames();
    host.Got<NetworkMessage<Forgotten>>();
    Assert.Empty(ann.View.Events);
  }

  [Fact]
  public void AMessageToSomeoneFromAnotherSessionGoesNowhere()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    host.Say(NetworkMessage.To(ann.Peer.LocalPlayer, new Number(1))); // Another game's object
    var old = host.Player("Ann");
    ann.Peer.Leave();
    world.Frames();
    host.Say(NetworkMessage.To(old, new Number(1)));
    world.Frames();
    Assert.Empty(host.Numbers);
    Assert.Empty(ann.Numbers);
  }

  [Fact]
  public void TypesNeedTheirOwnId()
  {
    var options = new NetworkOptions { GameId = "game" };
    var number = new NetworkMessageType<Number>(1, NetworkRule.Anyone, Delivery.Reliable);
    var sameId = new NetworkMessageType<Nothing>(1, NetworkRule.Anyone, Delivery.Reliable);
    var sameType = new NetworkMessageType<Number>(2, NetworkRule.Anyone, Delivery.Reliable);
    Assert.Throws<ArgumentException>(() => new NetworkPeer(options, [], [number, sameId], new FakeClock()));
    Assert.Throws<ArgumentException>(() => new NetworkPeer(options, [], [number, sameType], new FakeClock()));
  }

  [Fact]
  public void ReadyIsSeenByEveryone()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    Assert.True(ann.Peer.SetReady(true));
    Assert.True(ann.Peer.SetReady(true));
    world.Frames();
    foreach (var game in world.Games)
    {
      Assert.Same(game.Player("Ann"), game.Got<PlayerChangedEvent>().Player);
      Assert.Equal([false, true, false], game.Peer.Players.Select(x => x.IsReady));
    }

    host.Peer.SetReady(true);
    ann.Peer.SetReady(false);
    world.Frames();
    var eve = world.Join("Eve"); // Told when joining
    foreach (var game in world.Games)
      Assert.Equal([true, false, false, false], game.Peer.Players.Select(x => x.IsReady));

    host.Peer.Leave();
    Assert.False(host.Peer.LocalPlayer.IsReady);
    host.Peer.Host(new HostOptions { Name = "second" });
    Assert.False(host.Peer.SetReady(true));
  }

  [Fact]
  public void PingIsKnownForDirectConnectionsOnly()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    world.Join("Bob");
    Assert.Equal(42, host.Peer.GetPing(host.Player("Bob")));
    Assert.Equal(41, ann.Peer.GetPing(ann.Peer.HostPlayer));
    Assert.Null(ann.Peer.GetPing(ann.Player("Bob")));
    Assert.Null(ann.Peer.GetPing(ann.Peer.LocalPlayer));
  }

  [Fact]
  public void MessagesWaitWhileTheViewChanges()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    ann.View.OnEvent = evt =>
    {
      // The second message says the match starts
      if (evt is NetworkMessage<Number> { Data.Value: 2 })
      {
        ann.Peer.IsReceiving = false;
        ann.Root.SetStartView<SecondView>();
      }
    };
    for (var i = 1; i <= 4; ++i)
      host.Say(NetworkMessage.ToEveryone(new Number(i)));
    world.Frames();
    var bob = world.Add("Bob");
    bob.Peer.Join(NetworkWorld.Room);
    world.Clock.Advance(8); // Loading takes a while
    world.Frames();
    Assert.IsType<SecondView>(ann.View);
    Assert.Empty(ann.View.Events);

    ann.Peer.IsReceiving = true;
    ann.Frame();
    Assert.Equal([3, 4], ann.Numbers);
    Assert.IsType<PlayerJoinedEvent>(ann.View.Events[^1]);
    Assert.Equal(["Host", "Ann", "Bob"], ann.Names);

    // The new view sends too
    ann.Say(NetworkMessage.ToHost(new Number(9)));
    world.Frames();
    Assert.Equal(9, host.Numbers[^1]);
  }

  [Fact]
  public void APausedHostLetsNobodyDown()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    var bob = world.Join("Bob");
    host.Peer.IsReceiving = false;
    ann.Say(NetworkMessage.ToEveryone(new Number(1)));
    var eve = world.Add("Eve");
    eve.Peer.Join(NetworkWorld.Room);
    world.Frames();
    world.Clock.Advance(8);
    world.Frames();
    Assert.Empty(bob.Numbers); // Passed on when the host handles it

    host.Peer.IsReceiving = true;
    world.Frames();
    Assert.Equal([1], host.Numbers);
    Assert.Equal([1], bob.Numbers);
    Assert.Equal(NetworkState.Joined, eve.Peer.State);
  }

  [Fact]
  public void NobodyTimesOutWhileTheAnswerWaits()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Add("Ann");
    ann.Peer.Join(NetworkWorld.Room);
    world.Network.Step();
    ann.Frame(); // Says hello
    ann.Peer.IsReceiving = false;
    world.Frames();
    world.Clock.Advance(15);
    world.Frames();
    ann.Peer.IsReceiving = true;
    world.Frames();
    Assert.Equal(NetworkState.Joined, ann.Peer.State);
    Assert.Equal(["Host", "Ann"], host.Names);
  }

  [Fact]
  public void MessagesArriveInTheFrameTheyAreHandled()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    host.Say(NetworkMessage.ToEveryone(new Number(1)));
    host.Frame();
    world.Network.Step();
    ann.Frame();
    Assert.Equal([1], ann.Numbers);
  }

  [Fact]
  public void AListenerThatThrowsLosesNothingElse()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    ann.View.OnEvent = _ => { ann.View.OnEvent = null; throw new InvalidOperationException(); };
    host.Say(NetworkMessage.ToEveryone(new Number(1)));
    host.Say(NetworkMessage.ToEveryone(new Number(2)));
    host.Frame();
    world.Network.Step();
    Assert.Throws<InvalidOperationException>(ann.Frame);
    ann.Frame();
    Assert.Equal([1, 2], ann.Numbers);
  }

  [Fact]
  public void TooMuchWaitingDropsUnreliableMessagesThenThePlayer()
  {
    using var world = NewWorld();
    var host = world.Host(maxWaiting: 5000);
    var ann = world.Join("Ann");
    host.Peer.IsReceiving = false;
    for (var i = 0; i < 20; ++i)
      ann.Say(NetworkMessage.ToHost(new Position(new byte[1000])));
    world.Frames();

    // Handling them makes room again
    host.Peer.IsReceiving = true;
    host.Frame();
    Assert.Equal(5, host.View.Events.OfType<NetworkMessage<Position>>().Count());
    ann.Say(NetworkMessage.ToHost(new Number(7)));
    world.Frames();
    Assert.Equal([7], host.Numbers);

    host.Peer.IsReceiving = false;
    for (var i = 0; i < 100; ++i)
      ann.Say(NetworkMessage.ToHost(new Number(i)));
    world.Frames();
    host.Peer.IsReceiving = true;
    world.Frames();
    if (world.Network.KeepsWhatHasNoRoom)
    {
      Assert.Equal(Enumerable.Range(0, 100).Prepend(7), host.Numbers);
      return;
    }
    Assert.Equal(["Host"], host.Names);
    Assert.Equal(SessionReason.Error, ann.Got<PeerEndedEvent>().Reason);
    Assert.Equal(Enumerable.Range(0, host.Numbers.Length - 1).Prepend(7), host.Numbers); // Nothing after the one that was lost
  }

  [Fact]
  public void AClientThatCannotReachTheHostStops()
  {
    using var world = NewWorld();
    var host = world.Host();
    var ann = world.Join("Ann");
    ann.Connector.Last!.Full.Add(1);
    ann.Say(NetworkMessage.ToHost(new Position([1])));
    world.Frames();
    Assert.Equal(NetworkState.Joined, ann.Peer.State); // Unreliable ones may be lost
    ann.Say(NetworkMessage.ToHost(new Number(1)));
    world.Frames();
    Assert.Equal(NetworkState.Joined, ann.Peer.State); // Maybe the host is gone, and the link is about to say so
    world.Clock.Advance(1);
    world.Frames();
    Assert.Equal(SessionReason.Error, ann.Got<PeerEndedEvent>().Reason);
    Assert.Equal(["Host"], host.Names);
  }

  [Fact]
  public async Task LinksCanReportFromOtherThreads()
  {
    using var world = NewWorld();
    var host = world.Host();
    world.Join("Ann");
    world.Join("Bob");
    var events = host.Connector.Last!.Events;

    var senders = new[] { 1, 2 }.Select(connection => Task.Run(() =>
    {
      for (var i = 0; i < 500; ++i)
        events.Received(connection, [(byte)PacketKind.ToHost, 1, 0, (byte)i, (byte)(i / 256), 0, 0]);
    })).ToArray();
    while (!senders.All(x => x.IsCompleted))
      host.Frame();
    await Task.WhenAll(senders);

    var thread = 0;
    var game = new Thread(() =>
    {
      thread = Environment.CurrentManagedThreadId;
      events.Received(1, [(byte)PacketKind.ToHost, 4, 0]);
      host.Frame();
    });
    game.Start();
    game.Join();
    Assert.Equal(thread, host.View.EventThread); // On whichever thread runs the game

    foreach (var name in new[] { "Ann", "Bob" })
      Assert.Equal(Enumerable.Range(0, 500), host.View.Events.OfType<NetworkMessage<Number>>()
        .Where(x => x.Sender.Name == name).Select(x => x.Data.Value));
  }

  [Fact]
  public void ErrorsBecomeEvents()
  {
    using var world = NewWorld();
    var host = world.Host();
    var error = new Exception("broken");
    host.Connector.Last!.Events.Error(error);
    host.Frame();
    Assert.Same(error, host.Got<NetworkErrorEvent>().Exception);
    Assert.Equal(NetworkState.Hosting, host.Peer.State);
  }
}
