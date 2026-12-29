# Messages
A message is a type that implements *INetworkMessage*. To send one, dispatch a *NetworkMessage* with it in a view that has the
*NetworkSystem*.

```csharp
  public record CursorMoved(Vector2 Position) : INetworkMessage<CursorMoved>
  {
    public void Write(NetworkWriter writer) => writer.Write(Position);
    public static CursorMoved Read(NetworkReader reader) => new(reader.ReadVector2());
  }
```

## Who gets it

```csharp
  _queue.DispatchEvent(NetworkMessage.ToEveryone(new CursorMoved(position)));
  _queue.DispatchEvent(NetworkMessage.ToHost(new PlaceTile(3, 4)));
  _queue.DispatchEvent(NetworkMessage.To(player, new ClientMessage("Hello")));
```

| Dispatched with | On the host | On a client |
| --- | --- | --- |
| ToEveryone | Sent to all clients, then handled here | Sent to the host, then handled here. The host passes it on |
| ToHost | Handled here | Sent to the host, not handled here |
| To(player) | Sent to that player | Sent to the host, which passes it on |

"Handled here" means the listeners of this game get it. Without a session everything is handled here.

## Listening
Listen for *NetworkMessage&lt;T&gt;*. The sender's own messages and those from others arrive in the same way.

```csharp
  serviceProvider.AddEventListener<NetworkMessage<CursorMoved>>(evt =>
  {
    var player = evt.Sender;
    var position = evt.Data.Position;
    return true;
  });
```

- **Data**: What was sent. From another player it can be anything the type allows, so check that it makes sense
- **Sender**: Who sent it. The host makes sure of this, so it cannot be faked

## Writing and reading
*NetworkWriter* and *NetworkReader* know these types. For others write extension methods.

| Write | Read |
| --- | --- |
| bool | ReadBoolean |
| byte | ReadByte |
| short, ushort | ReadInt16, ReadUInt16 |
| int, long | ReadInt32, ReadInt64 |
| float, double | ReadSingle, ReadDouble |
| string | ReadString |
| byte[] | ReadBytes |
| Vector2 | ReadVector2 |
| Color | ReadColor |

*Read* has to read exactly what *Write* wrote. If it throws or something is left, the message is dropped and reported as a
*NetworkErrorEvent*.

## Order
- Messages from the host, and players joining and leaving, are seen in the same order by everyone.
- A client's own *ToEveryone* is the exception: the client handles it before the host has seen it. Use it for things that cannot
conflict, and *ToHost* for the rest.
- What comes in is handled right away and not a frame later, so nothing stays behind when a message changes the view.
