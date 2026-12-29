using BlueJay.Component.System;
using BlueJay.Core;
using BlueJay.Core.Interfaces;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Interfaces;
using BlueJay.Networking.Events;
using BlueJay.Networking.Steam.Events;
using BlueJay.Networking.Steam.Internal;
using BlueJay.Networking.Steam.Systems;
using BlueJay.Networking.Systems;
using BlueJay.Networking.Test;
using BlueJay.Views;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Everything together, registered and used the way a game does
/// </summary>
public class SteamNetworkingTests
{
  /// <summary>
  /// A view with both systems, or only the network's
  /// </summary>
  public class GameView : View
  {
    public readonly List<object> Events = new();
    public IEventQueue Queue = null!;
    protected virtual bool HasSteam => true;

    protected override void ConfigureProvider(IServiceProvider provider)
    {
      Queue = provider.GetRequiredService<IEventQueue>();
      if (HasSteam)
        provider.AddSystem<SteamSystem>();
      provider.AddSystem<NetworkSystem>();
      Record<NetworkMessage<Number>>(provider);
      Record<HostChangedEvent>(provider);
      Record<SessionsFoundEvent>(provider);
      Record<InviteAcceptedEvent>(provider);
      Record<PeerEndedEvent>(provider);
      Record<SteamOverlayEvent>(provider);
    }

    private void Record<T>(IServiceProvider provider) where T : notnull
      => provider.AddEventListener<T>(evt =>
      {
        Events.Add(evt);
        return true;
      });
  }

  public class PlainView : GameView
  {
    protected override bool HasSteam => false;
  }

  private sealed class Game
  {
    public readonly FakeSteamUser User;
    public readonly ServiceProvider Root;

    public Game(FakeSteamServers servers, string name)
    {
      User = servers.Add();
      Root = new ServiceCollection()
        .AddSingleton<IDeltaService>(new DeltaService())
        .AddSingleton<TimeProvider>(servers)
        .AddBlueJayEvents()
        .AddBlueJaySystem()
        .AddBlueJay()
        .AddBlueJaySteam(User.Session)
        .AddBlueJayNetworking(new NetworkOptions { GameId = "game" })
        .AddSteamNetworking()
        .AddSingleton<ISteamLobbyApi>(User)
        .AddSingleton<ISteamSocketsApi>(User)
        .AddNetworkMessage<Number>(1)
        .BuildServiceProvider();
      Root.SetStartView<GameView>();
      Peer.PlayerName = name;
    }

    public INetworkPeer Peer => Root.GetRequiredService<INetworkPeer>();
    public INetworkDirectory Directory => Root.GetRequiredService<INetworkDirectory>();
    public GameView View => (GameView)Root.GetRequiredService<IViewCollection>().Current!;
    public int[] Numbers => View.Events.OfType<NetworkMessage<Number>>().Select(x => x.Data.Value).ToArray();
  }

  private readonly FakeSteamServers _servers = new();

  private void Frames(int count, params Game[] games)
  {
    for (var i = 0; i < count; ++i)
    {
      _servers.Step(0.02);
      foreach (var game in games)
        game.View.Update();
    }
  }

  private Game[] Three(SessionVisibility visibility = SessionVisibility.Friends)
  {
    var games = new[] { "Host", "Ann", "Bob" }.Select(x => new Game(_servers, x)).ToArray();
    Assert.True(games[0].Peer.Host(new HostOptions { Name = "Room", Visibility = visibility }));
    Frames(4, games);
    foreach (var game in games.Skip(1))
    {
      Assert.True(game.Peer.Join(games[0].Peer.Address!.Value));
      Frames(30, games);
    }
    Assert.All(games, x => Assert.Equal(["Host", "Ann", "Bob"], x.Peer.Players.Select(y => y.Name)));
    return games;
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)] // Closing the game runs no view anymore
  public void ASessionGoesOnWithoutItsHost(bool closes)
  {
    var games = Three();
    var (host, ann, bob) = (games[0], games[1], games[2]);
    var address = host.Peer.Address;
    bob.View.Queue.DispatchEvent(NetworkMessage.ToEveryone(new Number(1)));
    Frames(10, games);
    Assert.All(games, x => Assert.Equal([1], x.Numbers));

    if (closes)
    {
      // The others go on meanwhile, as they do on other computers
      var frames = 0;
      host.User.Client.BeforeCallbacks = () =>
      {
        ++frames;
        Frames(1, ann, bob);
      };
      host.Root.Dispose();
      Assert.InRange(frames, 1, 30); // It did not wait until the time was over
      host.User.Session.Dispose();
    }
    else
      host.Peer.Leave();
    Frames(100, closes ? [ann, bob] : games);
    Assert.Equal(NetworkState.Hosting, ann.Peer.State);
    Assert.Equal(NetworkState.Joined, bob.Peer.State);
    Assert.All([ann, bob], x => Assert.Equal(address, x.Peer.Address)); // Invites keep working
    Assert.Single(bob.View.Events.OfType<HostChangedEvent>());
    Assert.Equal(ann.User.Client.UserId, _servers.Lobbies.Values.Single().Owner);

    bob.View.Queue.DispatchEvent(NetworkMessage.ToHost(new Number(2)));
    Frames(10, ann, bob);
    Assert.Equal([1, 2], ann.Numbers);
    if (closes)
      return;
    Assert.True(host.Peer.Join(address!.Value));
    Frames(60, games);
    Assert.Equal(["Ann", "Bob", "Host"], bob.Peer.Players.Select(x => x.Name));
  }

  [Fact]
  public void SearchesAndInvitesReachTheGame()
  {
    var games = Three(SessionVisibility.Public);
    var cat = new Game(_servers, "Cat");
    Assert.Equal(["steam"], cat.Directory.Connectors);
    Assert.True(cat.Directory.Search());
    Frames(3, cat);
    var found = Assert.Single(Assert.Single(cat.View.Events.OfType<SessionsFoundEvent>()).Sessions);
    Assert.Equal(("Room", 3, 4, games[0].Peer.Address), (found.Name, found.Players, found.MaxPlayers, found.Address));

    Assert.False(cat.Directory.OpenInvite());
    Assert.True(games[1].Directory.OpenInvite());
    cat.User.Client.Waiting.Enqueue(x => x.RaiseLobby(ulong.Parse(found.Address.Value)));
    Frames(1, cat);
    Assert.Equal(found.Address, Assert.Single(cat.View.Events.OfType<InviteAcceptedEvent>()).Address);
  }

  [Fact]
  public void AViewWithoutSteamSystemStillConnectsAndTheNextOneGetsItsEvents()
  {
    var game = new Game(_servers, "Ann");
    var views = game.Root.GetRequiredService<IViewCollection>();
    var first = game.View;
    views.SetCurrent<PlainView>();
    Assert.True(game.Peer.Host(new HostOptions()));
    game.User.Client.Waiting.Enqueue(x => x.RaiseOverlay(true));
    Frames(5, game);
    Assert.Equal(NetworkState.Hosting, game.Peer.State);
    Assert.DoesNotContain(game.View.Events, x => x is SteamOverlayEvent);
    views.SetCurrent<GameView>();
    Frames(2, game);
    Assert.Same(first, game.View);
    Assert.Single(game.View.Events.OfType<SteamOverlayEvent>());
  }

  [Fact]
  public void TheSessionEndsWithSteam()
  {
    var game = new Game(_servers, "Ann");
    game.Peer.Host(new HostOptions());
    Frames(5, game);
    game.User.Client.Waiting.Enqueue(x => x.RaiseClosed());
    Frames(1, game);
    Assert.Equal(SessionReason.Unavailable, Assert.Single(game.View.Events.OfType<PeerEndedEvent>()).Reason);
    Assert.Empty(game.Directory.Connectors);
    Assert.False(game.Peer.Host(new HostOptions()));
    game.Root.Dispose();
  }
}
