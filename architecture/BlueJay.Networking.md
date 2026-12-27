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
Connectors report from any thread into an inbox. On the game thread the session takes one report at a time: it handles it, passes it on, and dispatches its events before taking the next. Messages and players joining or leaving are therefore seen in the same order by the host and its clients. The exception is a client's own `ToEveryone`, which it handles before the host has seen it.

- Incoming messages use `DispatchEventNow`, so none stay behind in a view that was just left.
- `IsReceiving` stops all of this while views change. Everything waits in the inbox.
- On `PlayerJoinedEvent` the host sends the current state, also with `DispatchEventNow`. A normal dispatch goes out a frame later, after newer changes.
- Dispatch the last messages of a view before the frame it is left in. Its queue stops with it.

## When the host leaves
Another player becomes the host and the session goes on, in the lobby and during a match. Ids, names, ready states and the limits for joining stay. Everyone gets `PlayerLeftEvent` for the old host and then `HostChangedEvent`. `HostOptions.KeepWhenHostLeaves` turns this off, and the session then ends with the host.

The host always announces the next host in advance: the player who is in the session longest and can be reached. Nobody has to agree on it once the host is gone.

- **The host leaves.** It tells the clients, who hold new messages back and answer. It passes on everything sent before those answers, gives requests it did not handle to the next host, and says goodbye. This goes on in the background for at most 1.5 seconds, while the game that left is already offline. Nothing is lost if everyone answers in time. Starting another session right away cuts it short: the others still change hosts, but messages on their way can be lost.
- **The host vanishes.** The clients move once their connection times out. Messages on their way are lost, and the last ones may have reached only some players.

Clients reconnect to the new host with a secret token they got when joining, so a stranger cannot take their place. They have 10 seconds, after which their session ends with `HostLeft` and the new host reports them as left. Until they are back the new host keeps what they miss.

During the change `State` is `ChangingHost`. Messages can still be dispatched and are sent afterwards, `ToHost` to the new host. `To(player)` for the old host is dropped.

A client that lost only its own connection cannot tell that from the host vanishing. It tries the next host, who does not accept anyone while it is still a client, and its session ends after 10 seconds. If it was the next host itself, it becomes a host nobody returns to, and its session ends too. With only two players it stays the host of a session of its own.

What the game has to do:
- Keep what the host needs to know on every player.
- Send everyone the current state on `HostChangedEvent`, when `IsHost` is true.
- Check `IsHost` when it is needed, never remember it.

## One session, one object
`NetworkPeer` is what the game uses. The rules are in the internal `NetworkSession`, one object per session, in four files: shared, host, client and handover. The host and client are the same class because a client can become the host. It is apart from `NetworkPeer` because a host that left goes on handing over while the game is offline or already in another session.

## Problems
Nothing throws for network problems. A reliable message arrives, or the connection ends. A packet that makes no sense ends the connection of its sender. A message that cannot be read, or that its sender may not send, is dropped and reported as `NetworkErrorEvent`.

## Connectors
A connector is its own package and implements `INetworkConnector` and `INetworkLink`. It only moves bytes: players, joining, limits and saying goodbye are the same for all of them and live in the core.

For changing hosts a link also says where a client could be reached (`GetAddress`), connects to another host and keeps trying (`MoveTo`), and turns from a client into a host (`TakeOver`).
