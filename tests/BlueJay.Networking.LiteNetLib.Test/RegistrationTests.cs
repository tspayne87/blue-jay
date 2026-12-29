using BlueJay.Component.System;
using BlueJay.Core;
using BlueJay.Core.Interfaces;
using BlueJay.Events;
using BlueJay.Interfaces;
using BlueJay.Networking.Events;
using BlueJay.Networking.Test;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Networking.LiteNetLib.Test;

/// <summary>
/// Everything together, registered and used the way a game does
/// </summary>
public class RegistrationTests
{
  private static (INetworkPeer Peer, RecordingView View, ServiceProvider Root) Game(string name, LiteNetLibOptions options)
  {
    var root = new ServiceCollection()
      .AddSingleton<IDeltaService>(new DeltaService())
      .AddBlueJayEvents()
      .AddBlueJaySystem()
      .AddBlueJay()
      .AddBlueJayNetworking(new NetworkOptions { GameId = "registration test" })
      .AddLiteNetLibNetworking(options)
      .AddNetworkMessage<Number>(1)
      .BuildServiceProvider();
    root.SetStartView<FirstView>();
    var peer = root.GetRequiredService<INetworkPeer>();
    peer.PlayerName = name;
    return (peer, (RecordingView)root.GetRequiredService<IViewCollection>().Current!, root);
  }

  [Fact]
  public void AGameCanBeJoinedAndGoesOnWithoutItsHost()
  {
    var options = new LiteNetLibOptions { Port = RealLinks.FreePort() };
    var host = Game("Host", options);
    var ann = Game("Ann", options);
    var bob = Game("Bob", options);
    void Until(Func<bool> done) => RealLinks.Until(() =>
    {
      foreach (var game in new[] { host, ann, bob })
        game.View.Update();
      return done();
    }, 20);

    Assert.True(host.Peer.Host(new HostOptions { Name = "Room" }));
    Until(() => host.Peer.State == NetworkState.Hosting);
    foreach (var game in new[] { ann, bob })
    {
      Assert.True(NetworkAddress.TryParse(host.Peer.Address!.Value.ToString(), out var address)); // As a player would type it
      Assert.True(game.Peer.Join(address));
      Until(() => game.Peer.State == NetworkState.Joined);
    }
    Until(() => ann.Peer.Players.Count == 3);

    bob.View.Queue.DispatchEvent(NetworkMessage.ToEveryone(new Number(1)));
    Until(() => ann.View.Events.OfType<NetworkMessage<Number>>().Any());
    host.Peer.Leave();
    Until(() => ann.Peer.State == NetworkState.Hosting && bob.Peer.State == NetworkState.Joined);
    bob.View.Queue.DispatchEvent(NetworkMessage.ToHost(new Number(2)));
    Until(() => ann.View.Events.OfType<NetworkMessage<Number>>().Any(x => x.Data.Value == 2));

    // The old host comes back with the address of either player
    Assert.True(host.Peer.Join(bob.Peer.Address!.Value));
    Until(() => host.Peer.State == NetworkState.Joined && bob.Peer.Players.Count == 3);
    Assert.Equal(["Ann", "Bob", "Host"], bob.Peer.Players.Select(x => x.Name));

    host.Root.Dispose();
    bob.Root.Dispose();
    ann.Root.Dispose();
  }
}
