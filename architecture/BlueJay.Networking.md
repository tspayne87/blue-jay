# BlueJay Networking
The BlueJay Networking is meant to be a collection of events, systems, and service interfaces meant to handle connections, create lobbies for players, and handle communication between clients.  These services are meant to be in a seperate thread and fire events into the game through a connection between the main thread and the networking thread.  But this library is meant to help with other libraries like Stream and basic socket connections through .net to handle the traffic between the two different connectors, and will help the consumer of BlueJay Network just deal with the higher level networking interfaces and events without knowing which networking library is being used.

It has the core, direct connections in `BlueJay.Networking.LiteNetLib`, and Steam in `BlueJay.Networking.Steam`. A game can add both and choose when hosting.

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
- `IsReceiving` stops all of this while views change. Everything waits in the inbox. Turn it off in the old view's `Leave` and on in the new view's first `Update`. In `Enter` is too early when a message switches the view: the old view is still in the middle of handling what came in, and would get the rest too.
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
- Add `NetworkSystem` to the view players go to after leaving, such as the title. The old host needs updates for the 1.5 seconds it hands over.

## One session, one object
`NetworkPeer` is what the game uses. The rules are in the internal `NetworkSession`, one object per session, in four files: shared, host, client and handover. The host and client are the same class because a client can become the host. It is apart from `NetworkPeer` because a host that left goes on handing over while the game is offline or already in another session.

## Problems
Nothing throws for network problems. A reliable message arrives, or the connection ends. A packet that makes no sense ends the connection of its sender. A message that cannot be read, or that its sender may not send, is dropped and reported as `NetworkErrorEvent`.

## Hostile players
Everything from another computer can be made up. Limits have to hold for a changed game too, so when adding something that waits, keeps or repeats, give it one.

- At most 8 connections wait to say hello. When there are more, the source with the most of them loses its oldest.
- While a host leaves, each player has an equal part of `MaxWaitingBytes` for requests to the next host, who checks the total. A host that says it leaves and does not is left after 10 seconds.
- Names of players and sessions go through `CleanText`.
- What the game has to do, and what nobody prevents, is in the docs under "Playing Safely Online".

## Connectors
A connector is its own package and implements `INetworkConnector` and `INetworkLink`. It only moves bytes: players, joining, limits and saying goodbye are the same for all of them and live in the core.

A link also says who is behind a connection (`GetSource`), so one computer cannot take all the places for joining.

For changing hosts a link says where a client could be reached (`GetAddress`), prepares for the next host when this one leaves (`HandOver`), connects to another host and keeps trying (`MoveTo`), and turns from a client into a host (`TakeOver`). `MoveTo` returns the address others can join with from then on.

## Finding sessions
`INetworkDirectory` is for finding a session and being invited. A connector takes part by also implementing `INetworkSearch` or `INetworkInvites`, which so far only Steam does.

- `Connectors` are those that work right now. Without Steam it is not in there.
- `Search()` is answered by one `SessionsFoundEvent` per connector, also when nothing was found. It returns false if no connector can search.
- `OpenInvite()` invites friends to the current session. `InviteAcceptedEvent` comes when the player accepts one, also during another session: leave that first, then `Join` the address.
- `LaunchAddress` is set when an invite started the game. Check it once at the start.
- `HostOptions.Visibility` is `Friends` by default. `Private` needs an invite or the address, and only `Public` sessions are found by a search.

## Direct connections
`AddLiteNetLibNetworking()` adds the connector `udp`. An address is an IP address or a name, with or without a port, and can be several places separated by commas. All are tried at once and the first that answers is used.

- Hosting uses UDP port 11715, or any free one when that is taken. Always show players `Address`, not the port from the options. There is no search: the host passes the address on, and the others type it.
- Windows can ask about the firewall, also on clients, as any of them can become the host.
- Playing over the internet needs the host to forward the port. Changing hosts often does not work there, as the next host's router blocks the others. Those players end with `HostLeft`.
- Nothing is encrypted.
- The next host's addresses come from the host and from that player, who could name any computer. The host only passes on private addresses besides the one it sees, and clients leave out what cannot be right (`UdpAddress.Reachable`). A client tells its own addresses in the first message, not in the request to connect, so only a host that answered gets them.
- LiteNetLib calls back from its own threads, sometimes holding its own locks. `LiteNetLink` therefore never calls into it while holding its lock.

The core's tests run a second and third time over real connections on one computer, in `BlueJay.Networking.LiteNetLib.Test`: once as they are, and once with lost and late packets.

## Steam
`AddSteamNetworking()` adds the connector `steam`, next to `AddBlueJaySteam`. In each view add `SteamSystem` before `NetworkSystem`. An address is the id of a Steam lobby.

- **Lobby.** Everyone in the session is in one lobby, at most 250 players. Clients connect to the host over Steam's relays, so nobody forwards ports or sees an IP address. The host only lets in who is in the lobby, and Steam proves who that is.
- **Who hosts.** Steam knows an owner of a lobby, not a host. The host owns the lobby and writes its id in the lobby's data, which only the owner can do. New players connect to it when both are the same player, so no other member can pretend to host. After a crash that takes until Steam notices and the lobby was passed on.
- **Changing hosts.** The lobby stays, so the address and invites keep working. The next host is the one the core chose. Only the owner can change a lobby, so a host that leaves gives it to the next one first. After a crash Steam gives it to any member, who passes it on. A hostile one could keep it, which only affects new players.
- **Full or not joinable.** Steam itself refuses then. A lobby that is not joinable gives `NotAllowed`, not `NotJoinable`.
- **Search** finds public lobbies with room, of the same `GameId` and `GameVersion`, anywhere in the world.
- **Callbacks.** `SteamSystem` runs them. When it did not, such as while the game closes, the link does. Steam events from then wait for the next view with `SteamSystem`.
- **Slow players.** What does not fit in the inbox stays with Steam, so nobody is disconnected for it.
- **Leaving.** Steam's local copy still lists members of a lobby the player left. Only look at it while in the lobby.

The core's tests also run over this connector, with a fake Steam, in `BlueJay.Networking.Steam.Test`. With the real Steam it was checked on one computer with one account, connecting to itself. Not yet checked: two accounts, invites, and changing hosts.

## Sample
"Zones" in `BlueJay.Shared` is a lobby with ready checks and a turn-based grid of 5 by 5. To try it, start the app two or more times on one computer, host in one and join `127.0.0.1` in the others. "Play Alone" runs the same code without a session.

- A click asks the host with `PlaceZone`. The host answers everyone with `AddZone`, or only who asked with `ClientMessage`.
- `ZoneMatch` is a singleton that every player keeps up to date, with the rules in it. Turns and scores follow from the messages, so they are not sent.
- `MatchState` is the whole match. The same message starts one, helps someone who joins late, and is sent to everyone by a new host.
- The lobby and the grid share their network listeners (`AddZoneNetwork`), as players can join, leave and become the host in both. The listeners only change `ZoneMatch`, and the views react to `MatchChangedEvent`.
- With Steam running, the desktop app's lobby also hosts for friends or everyone, searches, and invites. Without Steam those buttons are gone (`INetworkDirectory.Connectors`). Only registering Steam, `SteamSystem` and the player's name are behind `STEAM`.
- An accepted invite works in the title, the lobby and the grid (`InviteAcceptedListener`), and one that started the game opens the lobby (`LaunchAddress`). The title is a `ZoneNetworkView` too, as `IsReceiving` stays off after the lobby otherwise.
- `tests/BlueJay.Shared.Test` plays it with several players without the screens. To see a host vanish, end one app with the task manager. The others go on after 10 seconds.
