using BlueJay.Component.System;
using BlueJay.Core;
using BlueJay.Core.Interfaces;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Interfaces;
using BlueJay.Networking.Connectors;
using BlueJay.Networking.Events;
using BlueJay.Networking.Systems;
using BlueJay.Views;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Networking.Test;

/// <summary>
/// A clock that only moves when told to
/// </summary>
internal sealed class FakeClock : TimeProvider
{
  private long _now = 1_000_000;
  public override long TimestampFrequency => 1000;
  public override long GetTimestamp() => _now;
  public void Advance(double seconds) => _now += (long)(seconds * 1000);
}

/// <summary>
/// Several games on one network, each with its own services and views, without a window
/// </summary>
internal sealed class NetworkWorld : IDisposable
{
  public readonly TestNetwork Network;
  public readonly FakeClock Clock = new();
  public readonly List<NetworkGame> Games = new();

  /// <summary>
  /// Creates a world without games
  /// </summary>
  public NetworkWorld(TestNetwork? network = null) => Network = network ?? new TestNetwork();

  /// <summary>
  /// Adds a game that is offline
  /// </summary>
  public NetworkGame Add(string name, string gameId = "game", string version = "1", int maxWaiting = 100_000)
  {
    var game = new NetworkGame(this, name, new NetworkOptions { GameId = gameId, GameVersion = version, MaxWaitingBytes = maxWaiting });
    Games.Add(game);
    return game;
  }

  /// <summary>
  /// Adds a game that hosts "room"
  /// </summary>
  public NetworkGame Host(int maxPlayers = 8, int maxWaiting = 100_000, bool keep = true)
  {
    var game = Add("Host", maxWaiting: maxWaiting);
    Assert.True(game.Peer.Host(new HostOptions { Name = "room", MaxPlayers = maxPlayers, KeepWhenHostLeaves = keep }));
    Frames();
    game.View.Events.Clear();
    return game;
  }

  /// <summary>
  /// Crashes a game
  /// </summary>
  public void Vanish(NetworkGame game)
  {
    Games.Remove(game);
    game.Connector.Last!.CutOff();
  }

  /// <summary>
  /// Adds a game that joined "room", or another session
  /// </summary>
  public NetworkGame Join(string name, NetworkAddress? address = null, int maxWaiting = 100_000)
  {
    var game = Add(name, maxWaiting: maxWaiting);
    Assert.True(game.Peer.Join(address ?? Room));
    Frames();
    Assert.Equal(NetworkState.Joined, game.Peer.State);
    foreach (var other in Games)
      other.View.Events.Clear();
    return game;
  }

  public static NetworkAddress Room => new("memory", "room");

  /// <summary>
  /// Connects to "room" without a session
  /// </summary>
  public (INetworkLink Link, RawEvents Events) Raw()
  {
    var events = new RawEvents();
    return (new TestConnector(Network).Join("room", events)!, events);
  }

  /// <summary>
  /// Runs frames of every game, with the network in between. Stops early when the network says nothing happens anymore
  /// </summary>
  public void Frames(int count = 6)
  {
    for (int i = 0, quiet = 0; i < count && quiet < 2; ++i)
    {
      foreach (var game in Games)
        game.Frame();
      quiet = Network.Step() ? 0 : quiet + 1;
    }
  }

  /// <summary>
  /// Sends something unreliable again until it arrives, but only on a network that loses packets. On any other it has to arrive at once
  /// </summary>
  public void AgainWhenLost(Action send, Func<bool> arrived)
  {
    for (var i = 0; Network.IsBad && i < 20 && !arrived(); ++i)
    {
      send();
      Frames();
    }
  }

  public void Dispose()
  {
    foreach (var game in Games)
    {
      game.Connector.Last?.Dispose(); // Nobody is left to answer a goodbye
      if (game.Peer.State != NetworkState.Offline)
        game.Connector.Last?.Events.Failed(SessionReason.Error);
      game.Peer.IsReceiving = false;
    }
    Network.Dispose();
  }
}

/// <summary>
/// The base of tests that can run on every kind of network
/// </summary>
public abstract class NetworkTests
{
  /// <summary>
  /// Creates the world for one test
  /// </summary>
  private protected virtual NetworkWorld NewWorld() => new();
}

/// <summary>
/// One game of a <see cref="NetworkWorld"/>
/// </summary>
internal sealed class NetworkGame
{
  public readonly TestConnector Connector;
  public readonly ServiceProvider Root;

  public NetworkGame(NetworkWorld world, string name, NetworkOptions options)
  {
    Connector = new TestConnector(world.Network);
    Root = new ServiceCollection()
      .AddSingleton<IDeltaService>(new DeltaService())
      .AddSingleton<TimeProvider>(world.Clock)
      .AddBlueJayEvents()
      .AddBlueJaySystem()
      .AddBlueJay()
      .AddBlueJayNetworking(options)
      .AddNetworkMessage<Number>(1)
      .AddNetworkMessage<Decision>(2, NetworkRule.HostOnly)
      .AddNetworkMessage<Position>(3, delivery: Delivery.Unreliable)
      .AddNetworkMessage<Nothing>(4)
      .AddNetworkMessage<Everything>(5)
      .AddSingleton<INetworkConnector>(Connector)
      .BuildServiceProvider();
    Root.SetStartView<FirstView>();
    Peer.PlayerName = name;
  }

  public INetworkPeer Peer => Root.GetRequiredService<INetworkPeer>();
  public RecordingView View => (RecordingView)Root.GetRequiredService<IViewCollection>().Current!;
  public NetworkPlayer Player(string name) => Peer.Players.Single(x => x.Name == name);
  public string[] Names => Peer.Players.Select(x => x.Name).ToArray();
  public void Frame() => View.Update();

  /// <summary>
  /// Dispatches a message in the current view, as the game would
  /// </summary>
  public void Say<T>(NetworkMessage<T> message) where T : INetworkMessage<T> => View.Queue.DispatchEvent(message);

  /// <summary>
  /// Dispatches a message in the current view without waiting for its next frame
  /// </summary>
  public void SayNow<T>(NetworkMessage<T> message) where T : INetworkMessage<T> => View.Queue.DispatchEventNow(message);

  /// <summary>
  /// Every number the view got, from itself too
  /// </summary>
  public int[] Numbers => View.Events.OfType<NetworkMessage<Number>>().Select(x => x.Data.Value).ToArray();

  /// <summary>
  /// The one event of a type the view got
  /// </summary>
  public T Got<T>() => Assert.Single(View.Events.OfType<T>());
}

/// <summary>
/// Records the network events that reach it
/// </summary>
public abstract class RecordingView : View
{
  public readonly List<object> Events = new();
  public Action<object>? OnEvent;
  public int? EventThread;
  public IEventQueue Queue = null!;

  protected override void ConfigureProvider(IServiceProvider provider)
  {
    Queue = provider.GetRequiredService<IEventQueue>();
    provider.AddSystem<NetworkSystem>();
    Record<PeerStartedEvent>(provider);
    Record<PeerFailedEvent>(provider);
    Record<PeerEndedEvent>(provider);
    Record<PlayerJoinedEvent>(provider);
    Record<PlayerLeftEvent>(provider);
    Record<PlayerChangedEvent>(provider);
    Record<HostChangedEvent>(provider);
    Record<NetworkMessage<Number>>(provider);
    Record<NetworkMessage<Decision>>(provider);
    Record<NetworkMessage<Position>>(provider);
    Record<NetworkMessage<Nothing>>(provider);
    Record<NetworkMessage<Everything>>(provider);
    Record<NetworkMessage<Forgotten>>(provider);
    Record<NetworkErrorEvent>(provider);
    Record<SessionsFoundEvent>(provider);
    Record<InviteAcceptedEvent>(provider);
  }

  private void Record<T>(IServiceProvider provider) where T : notnull
    => provider.AddEventListener<T>(evt =>
    {
      Events.Add(evt);
      EventThread = Environment.CurrentManagedThreadId;
      OnEvent?.Invoke(evt);
      return true;
    });
}

public class FirstView : RecordingView { }

public class SecondView : RecordingView { }

/// <summary>
/// Stands in for a session, to send packets no session would
/// </summary>
internal sealed class RawEvents : INetworkLinkEvents
{
  public readonly List<byte[]> Packets = new();
  public SessionReason? Ended;
  public void Started(string address) { }
  public void Failed(SessionReason reason) => Ended = reason;
  public void Connected(int connection) { }
  public void Received(int connection, ReadOnlySpan<byte> data) => Packets.Add(data.ToArray());
  public bool HasRoom(int connection) => true;
  public void Disconnected(int connection, SessionReason reason) => Ended = reason;
  public void Error(Exception exception) { }
}
