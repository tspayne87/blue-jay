# Direct Connections
*BlueJay.Networking.LiteNetLib* connects players by IP address over UDP. It is meant for playing on one network, and for trying things
out on one computer.

## Installation
```bash
  dotnet add package BlueJay.Networking.LiteNetLib
```

## Setup

```csharp
  serviceCollection.AddLiteNetLibNetworking(new LiteNetLibOptions { Port = 11715 });
```

## LiteNetLibOptions
- **Port**: The UDP port to host on, 11715 by default. If it is taken any free one is used, so always show players *Address*
- **DisconnectTimeout**: How long the other side may be silent before the connection counts as lost, 10 seconds by default

## Addresses
The host shows *INetworkPeer.Address* and the others type it. It can hold several places separated by commas, which are all tried.

| Address | |
| --- | --- |
| `udp:192.168.1.5:11715` | An IP address and a port |
| `udp:192.168.1.5` | With the port from the options |
| `udp:my-computer` | A name |

## Good to know
- Windows can ask about the firewall, also when joining, as any player can become the host.
- Over the internet the host has to forward the port. Changing hosts then often does not work.
- **Nothing is encrypted, and nobody proves who they are.** See [Playing Safely Online](/guide/networking-security).
- The other players get to know the IP address of the host, and of the player who would host next.
