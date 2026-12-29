# Multiplayer
*BlueJay.Networking* sends events to other players. You dispatch a message on the event queue, and the listeners of the other
players get it as the same event. One player hosts, the others connect to them. When the host leaves, another player takes over.

The same game code runs over direct connections, over Steam, and with no connection at all.

## 1. Install a connector
A connector is what moves the bytes. Add one, or both and let the player choose.

```bash
  dotnet add package BlueJay.Networking.LiteNetLib
  dotnet add package BlueJay.Networking.Steam
```

| | [Direct connections](/api/networking/direct) | [Steam](/api/steam/networking) |
| --- | --- | --- |
| Players join with | An IP address | An invite, a search, or the friends list |
| Over the internet | The host has to forward a port | Works by itself |
| Proves who a player is | No | Yes |
| Encrypted | No | Yes |
| Can be tried on one computer | Yes | No, each player needs a computer and an account |

## 2. Write the messages
A message writes itself and reads itself, in the same order.

```csharp
  public record PlaceTile(int X, int Y) : INetworkMessage<PlaceTile>
  {
    public void Write(NetworkWriter writer)
    {
      writer.Write(X);
      writer.Write(Y);
    }

    public static PlaceTile Read(NetworkReader reader) => new(reader.ReadInt32(), reader.ReadInt32());
  }
```

```csharp
  public record AddTile(int X, int Y, int PlayerId) : INetworkMessage<AddTile>
  {
    public void Write(NetworkWriter writer)
    {
      writer.Write(X);
      writer.Write(Y);
      writer.Write(PlayerId);
    }

    public static AddTile Read(NetworkReader reader) => new(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
  }
```

## 3. Register everything
Each type of message has its own number. *HostOnly* is for what the host decides, so nobody else can send it.

```csharp
  protected override void ConfigureServices(IServiceCollection serviceCollection)
  {
    serviceCollection.AddBlueJayNetworking(new NetworkOptions { GameId = "my-game", GameVersion = "1.0" });
    serviceCollection.AddLiteNetLibNetworking();

    serviceCollection.AddNetworkMessage<PlaceTile>(1);
    serviceCollection.AddNetworkMessage<AddTile>(2, NetworkRule.HostOnly);
  }
```

## 4. Connect the views
Add the *NetworkSystem* to every view that is shown during a session. Also add it to the view players go to after leaving, such as
the title: a host that left still hands the session over for a moment.

```csharp
  protected override void ConfigureProvider(IServiceProvider serviceProvider)
  {
    serviceProvider.AddSystem<NetworkSystem>();
    serviceProvider.AddEventListener<PlaceTileListener, NetworkMessage<PlaceTile>>();
    serviceProvider.AddEventListener<AddTileListener, NetworkMessage<AddTile>>();
  }
```

## 5. Host and join
Inject *INetworkPeer*. Both calls are answered by *PeerStartedEvent* or *PeerFailedEvent*.

```csharp
  _peer.PlayerName = "Ann";
  _peer.Host(new HostOptions { Name = "Ann's game", MaxPlayers = 4 });

  // Once it started, show this so others can join
  var address = _peer.Address?.ToString();
```

```csharp
  // Such as udp:192.168.1.5:11715
  if (NetworkAddress.TryParse(text, out var address))
    _peer.Join(address);
```

## 6. Ask the host
For anything with rules, ask the host. It checks the request and tells everyone the result.

```csharp
  _queue.DispatchEvent(NetworkMessage.ToHost(new PlaceTile(3, 4)));
```

```csharp
  /// Only runs on the host
  public class PlaceTileListener : EventListener<NetworkMessage<PlaceTile>>
  {
    private readonly Board _board;
    private readonly IEventQueue _queue;

    public PlaceTileListener(Board board, IEventQueue queue)
    {
      _board = board;
      _queue = queue;
    }

    public override void Process(IEvent<NetworkMessage<PlaceTile>> evt)
    {
      var (x, y) = evt.Data.Data;
      var player = evt.Data.Sender;

      // Now and not next frame, so the next request is already checked against this one
      if (_board.CanPlace(player.Id, x, y))
        _queue.DispatchEventNow(NetworkMessage.ToEveryone(new AddTile(x, y, player.Id)));
    }
  }
```

```csharp
  /// Runs for every player, the host too
  public class AddTileListener : EventListener<NetworkMessage<AddTile>>
  {
    private readonly Board _board;

    public AddTileListener(Board board)
    {
      _board = board;
    }

    public override void Process(IEvent<NetworkMessage<AddTile>> evt)
      => _board.Place(evt.Data.Data.PlayerId, evt.Data.Data.X, evt.Data.Data.Y);
  }
```

Without a session the player is the host, so this also works for one player.

## 7. Help those who missed something
Someone who joins late has missed every earlier message. After a change of host, players can have missed the last ones. Both are
solved by a message with the whole state of the game, here *BoardState*.

```csharp
  serviceProvider.AddEventListener<PlayerJoinedEvent>(evt =>
  {
    // Now, or a newer message could overtake it
    if (peer.IsHost)
      queue.DispatchEventNow(NetworkMessage.To(evt.Player, board.GetState()));
    return true;
  });
  serviceProvider.AddEventListener<HostChangedEvent>(evt =>
  {
    if (peer.IsHost)
      queue.DispatchEventNow(NetworkMessage.ToEveryone(board.GetState()));
    return true;
  });
```

Keep the state in a singleton, as views do not share scoped services. Every player needs all of it, since anyone can become the
host.

## Sample
*Zones* in the BlueJay repository is a small turn-based game with a lobby, ready checks, late joining and changing hosts. Start the
app twice, host in one and join `127.0.0.1` in the other.

## More
- [What can be sent, and in which order](/api/networking/messages)
- [Players, and the session](/api/networking/peer)
- [When the host leaves](/api/networking/changing-hosts)
- [Already have networking code?](/guide/moving-to-networking)
