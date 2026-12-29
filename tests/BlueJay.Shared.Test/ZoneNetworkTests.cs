using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using BlueJay.Component.System;
using BlueJay.Core;
using BlueJay.Core.Interfaces;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Interfaces;
using BlueJay.Networking;
using BlueJay.Networking.Events;
using BlueJay.Networking.LiteNetLib;
using BlueJay.Shared.Games.Zones;
using BlueJay.Shared.Games.Zones.Messages;
using BlueJay.Views;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Shared.Test;

/// <summary>
/// Tests for zones with several players over real connections on this computer, without the screens
/// </summary>
public sealed class ZoneNetworkTests : IDisposable
{
  private readonly List<Player> _players = new();

  [Fact]
  public void EveryoneSeesTheSameMatchAndOnlyTheHostDecides()
  {
    var (host, ann, bob) = Start();
    Assert.All(_players, x => Assert.Equal(["Host", "Ann", "Bob"], x.Match.Seats.Select(y => y.Name)));

    ann.Ask(3);
    Until(() => ann.Messages.Count == 1);
    Assert.Equal("It is not your turn", ann.Messages[0]);
    host.Ask(3);
    Until(() => ann.IsNext);
    ann.Ask(3);
    ann.Ask(4);
    ann.Ask(5); // Before the answer to the last one
    Until(() => ann.Messages.Count == 3);
    Assert.Equal(["That cell is taken", "It is not your turn"], ann.Messages.Skip(1));
    Until(() => bob.IsNext);
    AssertSame();
    Assert.Empty(host.Messages.Concat(bob.Messages));

    // A client cannot decide
    bob.Queue.DispatchEvent(NetworkMessage.ToEveryone(new AddZone(9, bob.Peer.LocalPlayer.Id)));
    bob.Ask(10);
    Until(() => _players.All(x => !x.Match.IsFree(10)));
    Assert.All(_players, x => Assert.True(x.Match.IsFree(9)));
  }

  [Fact]
  public void SomeoneCanJoinDuringTheMatch()
  {
    var (host, ann, bob) = Start();
    host.Ask(0);
    Until(() => ann.IsNext);
    var cat = Join("Cat", host);
    Until(() => _players.All(x => x.Match.Seats.Count == 4));
    AssertSame();
    foreach (var player in new[] { ann, bob, cat })
    {
      Until(() => player.IsNext);
      player.Ask(FirstFree(player));
    }
    Until(() => _players.All(x => x.Match.IsTurnOf(host.Peer.LocalPlayer.Id)));
    AssertSame();
  }

  [Fact]
  public void AnInviteLeavesOneMatchForAnother()
  {
    var (host, ann, bob) = Start();
    var other = new Player("Other");
    _players.Add(other);
    Assert.True(other.Peer.Host(new HostOptions()));
    Until(() => other.Peer.State == NetworkState.Hosting);

    // The one they are in already
    ann.Queue.DispatchEvent(new InviteAcceptedEvent(ann.Peer.Address!.Value));
    Until(() => ann.Match.Seats.Count == 3 && ann.Peer.State == NetworkState.Joined);
    host.Ask(0);
    Until(() => ann.IsNext);

    ann.Queue.DispatchEvent(new InviteAcceptedEvent(other.Peer.Address!.Value));
    Until(() => ann.Peer.HostPlayer.Name == "Other" && ann.Peer.State == NetworkState.Joined);
    Assert.False(ann.Match.IsRunning);
    Assert.Empty(ann.Match.Notice);
    Until(() => bob.IsNext && !host.Match.Seats[1].IsPlaying);

    ann.Queue.DispatchEvent(new InviteAcceptedEvent(new NetworkAddress("steam", "5")));
    Until(() => ann.Match.Notice == "That invite does not work");
    Assert.Equal(NetworkState.Offline, ann.Peer.State);
  }

  [Fact]
  public void TheMatchGoesOnWithoutTheHost()
  {
    var (host, ann, bob) = Start();
    host.Ask(0);
    Until(() => ann.IsNext);
    ann.Ask(1);
    Until(() => bob.IsNext);
    host.Peer.Leave();
    bob.Ask(2); // Maybe the old host gets it, maybe the new one
    Until(() => ann.Peer.State == NetworkState.Hosting && bob.Peer.State == NetworkState.Joined && !host.Match.IsRunning);
    Until(() => ann.IsNext && !ann.Match.IsFree(2));

    // The old host can come back, as a new player
    Assert.True(host.Peer.Join(ann.Peer.Address!.Value));
    Until(() => host.Match.Seats.Count == 4);
    while (!ann.Match.IsOver)
    {
      var next = _players.Single(x => x.IsNext);
      var cell = FirstFree(next);
      next.Ask(cell);
      Until(() => _players.All(x => !x.Match.IsFree(cell)));
    }
    AssertSame();
    Assert.Equal([false, true, true, true], bob.Match.Seats.Select(x => x.IsPlaying));

    ann.Queue.DispatchEvent(NetworkMessage.ToEveryone(new MatchEnded()));
    Until(() => _players.All(x => !x.Match.IsRunning));
    Until(() => _players.All(x => x.Peer.Players.All(y => !y.IsReady)));
  }

  [Fact]
  public void TheNewHostRepairsWhatOthersMissed()
  {
    var (host, ann, bob) = Start();
    host.Ask(0);
    Until(() => _players.All(x => !x.Match.IsFree(0)));
    bob.Match.Load(ZoneMatch.NewMatch([(99, "Wrong")])); // As if the last messages of a crashed host never came
    host.Peer.Leave();
    Until(() => bob.Match.Seats.Count == 3 && bob.Peer.State == NetworkState.Joined);
    _players.Remove(host);
    AssertSame();
    Assert.True(ann.Peer.IsHost);
    host.Root.Dispose();
  }

  [Fact]
  public void AHostLeavingTheLobbyChangesNothingElse()
  {
    var (host, ann, bob) = Lobby();
    host.Peer.Leave();
    Until(() => ann.Peer.State == NetworkState.Hosting && bob.Peer.State == NetworkState.Joined);
    ann.Queue.DispatchEvent(NetworkMessage.To(ann.Peer.Players.Single(x => x.Name == "Bob"), new ClientMessage("last")));
    Until(() => bob.Messages.Contains("last"));
    Assert.True(bob.Peer.LocalPlayer.IsReady);
    Assert.False(bob.Match.IsRunning);
  }

  [Fact]
  public void TheEndOfTheSessionEndsTheMatch()
  {
    var (host, ann, bob) = Start();
    host.Peer.Kick(host.Peer.Players.Single(x => x.Name == "Ann"));
    Until(() => !ann.Match.IsRunning);
    Assert.Equal("The session ended: Kicked", ann.Match.Notice);
    Until(() => !bob.Match.Seats[1].IsPlaying);
    bob.Peer.Leave();
    Until(() => !bob.Match.IsRunning);
    Assert.Empty(bob.Match.Notice);
    Until(() => host.IsNext && !host.Match.Seats[2].IsPlaying);
  }

  [Fact]
  public void OnePlayerNeedsNoSession()
  {
    var alone = Add("Me");
    alone.Queue.DispatchEvent(NetworkMessage.ToEveryone(ZoneMatch.NewMatch([(alone.Peer.LocalPlayer.Id, "Me")])));
    Until(() => alone.IsNext);
    for (var cell = 0; cell < 25; ++cell)
      alone.Ask(cell);
    Until(() => alone.Match.IsOver);
    alone.Ask(0);
    Until(() => alone.Messages.Count > 0);
    Assert.Equal(["The match is over"], alone.Messages);
  }

  private static int FirstFree(Player player) => Enumerable.Range(0, 25).First(player.Match.IsFree);

  private void AssertSame()
  {
    foreach (var player in _players)
    {
      Assert.Equal(_players[0].Match.Seats, player.Match.Seats);
      Assert.Equal(_players[0].Match.CurrentSeat, player.Match.CurrentSeat);
      Assert.Equal(_players[0].Match.GetState().Cells, player.Match.GetState().Cells);
    }
  }

  private (Player Host, Player Ann, Player Bob) Lobby()
  {
    var host = Add("Host");
    Assert.True(host.Peer.Host(new HostOptions()));
    Until(() => host.Peer.State == NetworkState.Hosting);
    var (ann, bob) = (Join("Ann", host), Join("Bob", host));
    Assert.True(ann.Peer.SetReady(true) && bob.Peer.SetReady(true));
    Until(() => host.Peer.Players.Count(x => x.IsReady) == 2 && ann.Peer.Players.Count(x => x.IsReady) == 2);
    return (host, ann, bob);
  }

  private (Player Host, Player Ann, Player Bob) Start()
  {
    var (host, ann, bob) = Lobby();
    host.Queue.DispatchEvent(NetworkMessage.ToEveryone(ZoneMatch.NewMatch(host.Peer.Players.Select(x => (x.Id, x.Name)))));
    Until(() => _players.All(x => x.Match.IsRunning));
    return (host, ann, bob);
  }

  private Player Join(string name, Player host)
  {
    var player = Add(name);
    Assert.True(player.Peer.Join(host.Peer.Address!.Value));
    Until(() => player.Peer.State == NetworkState.Joined);
    return player;
  }

  private Player Add(string name)
  {
    _players.Add(new Player(name));
    return _players[^1];
  }

  private void Until(Func<bool> done)
  {
    var clock = Stopwatch.StartNew();
    do
    {
      Assert.True(clock.Elapsed.TotalSeconds < 20, "It took too long");
      foreach (var player in _players)
        player.View.Update();
      Thread.Sleep(1);
    }
    while (!done());
  }

  public void Dispose()
  {
    // Clients first, so nobody has to become the host
    for (var i = _players.Count - 1; i >= 0; --i)
      _players[i].Root.Dispose();
  }

  /// <summary>
  /// One game, with everything of the sample but the screens
  /// </summary>
  private sealed class Player
  {
    private static int _lastPort = Random.Shared.Next(20_000, 40_000);

    public readonly ServiceProvider Root;
    public readonly PlainView View;

    public Player(string name)
    {
      Root = new ServiceCollection()
        .AddSingleton<IDeltaService>(new DeltaService())
        .AddBlueJayEvents()
        .AddBlueJaySystem()
        .AddBlueJay()
        .AddBlueJayNetworking(new NetworkOptions { GameId = "zones test" })
        .AddLiteNetLibNetworking(new LiteNetLibOptions { Port = FreePort() })
        .AddZones()
        .BuildServiceProvider();
      Root.SetStartView<PlainView>();
      View = (PlainView)Root.GetRequiredService<IViewCollection>().Current!;
      Peer.PlayerName = name;
    }

    public INetworkPeer Peer => Root.GetRequiredService<INetworkPeer>();
    public ZoneMatch Match => Root.GetRequiredService<ZoneMatch>();
    public IEventQueue Queue => View.Queue;
    public List<string> Messages => View.Messages;
    public bool IsNext => Match.IsTurnOf(Peer.LocalPlayer.Id);
    public void Ask(int cell) => Queue.DispatchEvent(NetworkMessage.ToHost(new PlaceZone((byte)cell)));

    /// <summary>
    /// A port the system does not hand out to others
    /// </summary>
    private static int FreePort()
    {
      while (true)
        try
        {
          var port = Interlocked.Increment(ref _lastPort);
          using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { ExclusiveAddressUse = true };
          socket.Bind(new IPEndPoint(IPAddress.Any, port));
          return port;
        }
        catch (SocketException)
        {
          // Taken, so the next one
        }
    }
  }

  /// <summary>
  /// A view with only the network
  /// </summary>
  private sealed class PlainView : View
  {
    public readonly List<string> Messages = new();
    public IEventQueue Queue = null!;

    protected override void ConfigureProvider(IServiceProvider provider)
    {
      Queue = provider.GetRequiredService<IEventQueue>();
      provider.AddZoneNetwork();
      provider.AddEventListener<NetworkMessage<ClientMessage>>(x =>
      {
        Messages.Add(x.Data.Text);
        return true;
      });
    }
  }
}
