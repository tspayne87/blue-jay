# BlueJay Networking
The BlueJay Networking is meant to be a collection of events, systems, and service interfaces meant to handle connections, create lobbies for players, and handle communication between clients.  These services are meant to be in a seperate thread and fire events into the game through a connection between the main thread and the networking thread.  But this library is meant to help with other libraries like Stream and basic socket connections through .net to handle the traffic between the two different connectors, and will help the consumer of BlueJay Network just deal with the higher level networking interfaces and events without knowing which networking library is being used.

So far it has the core. No connector exists yet, so it cannot reach another computer.

## Messages are events
The game talks to the network only through the event queue. It dispatches a `NetworkMessage<T>`, and the other players' listeners get the same event. `NetworkSystem` adds one listener per registered message to its view's queue, ahead of the game's listeners, which does the sending. Add the system to every view shown during a session.

| Dispatched with | On the host | On a client |
| --- | --- | --- |
| `ToEveryone` | Sent to all clients, then handled here | Sent to the host, then handled here |
| `ToHost` | Handled here only | Sent to the host, not handled here |
| `To(player)` | Sent to that player, or handled here if it is the host | Sent to the host, which passes it on, or handled here if it is the client itself |

Without a session everything is handled locally and the local player is the host, so a game for one player uses the same code.

A message type implements `INetworkMessage<T>` with a `Write` and a `Read`, and is registered with `AddNetworkMessage<T>(id)`. A type that is not registered is only handled locally. `NetworkRule.HostOnly` is for what the host decides.

## One host
Clients only connect to the host. The host sets the sender of every message, passes messages on, and decides who is in the session. Something with rules is sent `ToHost`, and the host answers everyone.

## Order
Connectors report from any thread into an inbox. On the game thread `NetworkPeer` takes one report at a time: it handles it, passes it on, and dispatches its events before taking the next. Messages and players joining or leaving are therefore seen in the same order by the host and its clients. The exception is a client's own `ToEveryone`, which it handles before the host has seen it.

- Incoming messages use `DispatchEventNow`, so none stay behind in a view that was just left.
- `IsReceiving` stops all of this while views change. Everything waits in the inbox.
- On `PlayerJoinedEvent` the host sends the current state, also with `DispatchEventNow`. A normal dispatch goes out a frame later, after newer changes.
- Dispatch the last messages of a view before the frame it is left in. Its queue stops with it.

## Problems
Nothing throws for network problems. A reliable message arrives, or the connection ends. A packet that makes no sense ends the connection of its sender. A message that cannot be read, or that its sender may not send, is dropped and reported as `NetworkErrorEvent`.

## Connectors
A connector is its own package and implements `INetworkConnector` and `INetworkLink`. It only moves bytes: players, joining, limits and saying goodbye are the same for all of them and live in the core.
