# Moving a game to BlueJay.Networking
For a game that already sends its own messages between a host and clients, and handles them through the event queue. The listeners
mostly stay. What goes away is the code around them: the peer, the packets, the threads and the big switch statements.

## What becomes what
| Before | After |
| --- | --- |
| One message class with a type and *object* data | *NetworkMessage&lt;T&gt;*, with one type per message |
| An enum of message types | The number given to *AddNetworkMessage* |
| A switch that writes and one that reads | *Write* and *Read* on the message itself |
| "This is only for the server" | *NetworkMessage.ToHost* |
| "This is for everyone" | *NetworkMessage.ToEveryone* |
| Sending to everyone with the id of one player in it | *NetworkMessage.To(player, ...)* |
| A player id inside the message | *Sender*, which cannot be faked |
| Separate classes for host and client | *INetworkPeer*, and *IsHost* where it matters |
| Objects that are kept the same on every computer | Not included. Send a message when something changes |

## 1. Turn the messages into types
Before:

```text
  case MessageType.PlaceZone:
    message.Write((byte)data.Zone);
    message.Write(data.Position);
    break;

  // And in another file
  case MessageType.PlaceZone:
    msg.Data = new PlaceZone() { Zone = (Zone)message.ReadByte(), Position = message.ReadHex() };
    break;
```

After:

```csharp
  public record PlaceZone(Zone Zone, Hex Position) : INetworkMessage<PlaceZone>
  {
    public void Write(NetworkWriter writer)
    {
      writer.Write((byte)Zone);
      writer.Write(Position);
    }

    public static PlaceZone Read(NetworkReader reader) => new((Zone)reader.ReadByte(), reader.ReadHex());
  }
```

Types of your own, such as *Hex* here, are extension methods.

```csharp
  public static class HexNetworkExtensions
  {
    public static void Write(this NetworkWriter writer, Hex hex)
    {
      writer.Write(hex.Q);
      writer.Write(hex.R);
    }

    public static Hex ReadHex(this NetworkReader reader) => new(reader.ReadInt32(), reader.ReadInt32());
  }
```

## 2. Register them
Make everything *HostOnly* that only the host should decide. Usually that is every message but the requests.

```csharp
  serviceCollection.AddNetworkMessage<PlaceZone>(1);
  serviceCollection.AddNetworkMessage<AddZone>(2, NetworkRule.HostOnly);
  serviceCollection.AddNetworkMessage<ClientMessage>(3, NetworkRule.HostOnly);
```

## 3. Change what is dispatched

```text
  // Before
  _queue.DispatchEvent(new NetworkMessage(MessageType.PlaceZone, data, true));

  // After
  _queue.DispatchEvent(NetworkMessage.ToHost(new PlaceZone(zone, position)));
```

## 4. Change the listeners
The check of the type and the cast go away. A note for one player goes to that player, and the client does not have to compare ids.

```csharp
  public class PlaceZoneListener : EventListener<NetworkMessage<PlaceZone>>
  {
    private readonly GameService _game;
    private readonly IEventQueue _queue;

    public PlaceZoneListener(GameService game, IEventQueue queue)
    {
      _game = game;
      _queue = queue;
    }

    public override void Process(IEvent<NetworkMessage<PlaceZone>> evt)
    {
      var (zone, position) = evt.Data.Data;
      var sender = evt.Data.Sender;
      if (_game.CurrentPlayer != sender.Id)
        _queue.DispatchEventNow(NetworkMessage.To(sender, new ClientMessage("It is not your turn")));
      else
        _queue.DispatchEventNow(NetworkMessage.ToEveryone(new AddZone(zone, position)));
    }
  }
```

The host now answers with *DispatchEventNow*. With *DispatchEvent* the answer waits a frame, and a second request in the same frame
would be checked against the old state.

## 5. Replace synced objects
If the game keeps objects such as a player's score the same on every computer, choose for each value:
- **Everyone can work it out**, such as a score that follows from the tiles. Update it in the listener of the message that changes it.
- **The host decides it.** Send the new value in a *HostOnly* message.
- **The library already has it**: names, who is ready, who hosts, and who is there are on *INetworkPeer.Players*.

## 6. Remove what is left
- **The peer and its thread.** Register a connector and use *INetworkPeer*. Events arrive on the game thread, so locks for them can go.
- **Starting and stopping per view.** The session is shared by every view. Add *NetworkSystem* to each, and see
[Changing views](/api/networking/peer#changing-views).
- **"The host is gone, back to the menu".** Another player takes over. See [When the host leaves](/api/networking/changing-hosts) for
what the game has to do, or turn it off with *KeepWhenHostLeaves*.

## Things to look out for
- Player ids are given by the session and are not always 0, 1, 2. Do not use them as a position in a list.
- *IsHost* can change during a match. Do not store it.
- What the host alone knew, such as the cards left in a deck, is lost with it unless every player keeps it. Then others can cheat by
looking. For such a game turn *KeepWhenHostLeaves* off.
- Change *GameVersion* whenever a message changes, so old and new versions do not connect.
