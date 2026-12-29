# Multiplayer over Steam
Connects players with [BlueJay.Networking](/api/networking/introduction) through a Steam lobby. Players need no address and no open
ports, and do not see each other's IP address.

::: warning
Tested with one account on one computer so far, not yet between players.
:::

## Setup
Start Steam and register it as in the [introduction](/api/steam/introduction), then add the network.

```csharp
  serviceCollection.AddBlueJaySteam(_steam);
  serviceCollection.AddBlueJayNetworking(new NetworkOptions { GameId = "my-game", GameVersion = "1.0" });
  serviceCollection.AddSteamNetworking();
```

Add both systems to each view, Steam's first.

```csharp
  serviceProvider.AddSystem<SteamSystem>();
  serviceProvider.AddSystem<NetworkSystem>();
```

## Hosting

```csharp
  _peer.PlayerName = _steam.UserName;
  _peer.Host(new HostOptions { Name = "Ann's game", Connector = "steam", Visibility = SessionVisibility.Friends });
```

*Host* returns false when Steam is not running or offline. *INetworkDirectory.Connectors* tells before that.

## Joining
There are four ways, all with [INetworkDirectory](/api/networking/directory):
- *OpenInvite* lets the host or anyone else in the session invite friends
- A friend picks "Join Game" in Steam's friends list, unless the session is private. This arrives like an invite
- *Search* finds public sessions of the same *GameId* and *GameVersion*
- The address, `steam:` and the id of the lobby, for testing

Handle both *InviteAcceptedEvent* and *LaunchAddress*, or invites do nothing.

## Good to know
- At most 250 players fit in a lobby.
- The address stays the same when the host changes, so invites keep working.
- When a session is full or closed for others, Steam refuses by itself. Closed ones give *NotAllowed*, not *NotJoinable*.
- When the player closes Steam the session ends with *Unavailable*.
- With Valve's test app 480, accepting an invite while the game is closed starts Valve's game instead of yours.
- To try it you need two computers with an account each.
