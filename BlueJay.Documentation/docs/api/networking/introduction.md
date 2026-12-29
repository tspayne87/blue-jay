# Networking Nuget Package
*BlueJay.Networking* sends events between players. It works on its own for one player, and needs a connector package to connect. The
[Multiplayer guide](/guide/networking) shows how to use it from start to end.

## Installation
```bash
  dotnet add package BlueJay.Networking
```

The connectors bring it with them:
- **BlueJay.Networking.LiteNetLib**: [Direct connections](/api/networking/direct) by IP address
- **BlueJay.Networking.Steam**: [Steam](/api/steam/networking), with invites and a search

## Setup

```csharp
  serviceCollection.AddBlueJayNetworking(new NetworkOptions { GameId = "my-game", GameVersion = "1.0" });
```

## NetworkOptions
- **GameId**: Tells games apart, players can only join a host with the same one
- **GameVersion**: Players can only join a host with the same one. Change it whenever a message changes
- **MaxWaitingBytes**: How much from one player may wait to be handled, 8 MB by default. It has to hold what arrives while the game
loads

## AddNetworkMessage
Registers a type of message. A type that is not registered is only handled locally.
- **id**: The number that stands for the type, different for each and the same for everyone
- **rule**: *Anyone*, or *HostOnly* for what the host decides
- **delivery**: *Reliable* arrives, in order. *Unreliable* can be lost, late or arrive twice, for things sent many times a second

```csharp
  serviceCollection.AddNetworkMessage<PlaceTile>(1);
  serviceCollection.AddNetworkMessage<AddTile>(2, NetworkRule.HostOnly);
  serviceCollection.AddNetworkMessage<CursorMoved>(3, NetworkRule.Anyone, Delivery.Unreliable);
```

## NetworkSystem
Connects a view to the network. In a view without it nothing is sent, and what comes in waits. With Steam add *SteamSystem* first.

```csharp
  serviceProvider.AddSystem<NetworkSystem>();
```

## Services
| Service | What it does |
| --- | --- |
| [INetworkPeer](/api/networking/peer) | The session: hosting, joining, players |
| [INetworkDirectory](/api/networking/directory) | Searching for sessions and invites |

## Limits
| | |
| --- | --- |
| Players in a session | 256, with the host. 250 on Steam |
| A reliable message | About 512 KB |
| An unreliable message | 1024 bytes |
| A player's name | 32 characters |

A message that is too large is not sent, and reported as a *NetworkErrorEvent*.

## Not included
Text chat, voice chat, dedicated servers, prediction, and keeping entities the same by themselves. Everything goes through messages.
