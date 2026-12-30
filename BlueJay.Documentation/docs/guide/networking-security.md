# Playing Safely Online
What other players send can be anything, as they can change their copy of the game. This page is about what *BlueJay.Networking* does
about that, and what is left for the game.

## What the library does
- A packet can only become one of the messages the game registered. Nothing in it can choose another type, run code or open files.
- Sizes are checked before anything is read. A packet that makes no sense costs its sender the connection, and a message that cannot be
  read is dropped and reported as a *NetworkErrorEvent*.
- What one player can leave waiting is limited, also while the host changes.
- One computer cannot use up all the places for joining, as far as its address shows. Players behind the same router share an address.
- The host sets the *Sender* of every message, so players cannot pretend to be each other.
- Names of players and sessions fit on one line, and cannot hide or turn around the text next to them.
- With direct connections the next host can only be at addresses that make sense. Players do not connect to low ports, to a whole network at
  once, or to private networks neither they nor the host are on.
- On Steam only the owner of the lobby can say who hosts.

## What the game has to do
Use *NetworkRule.HostOnly* for everything the host decides. Without it any player can send the message.

```csharp
  serviceCollection
    .AddNetworkMessage<PlaceTile>(1) // A request, from anyone
    .AddNetworkMessage<AddTile>(2, NetworkRule.HostOnly); // The answer
```

- **Check requests** on the host: is it their turn, is the cell free, is the number in range? An error in a listener is not caught and can end
  the game.
- **Check counts** in *Read* against *reader.Remaining* before creating a list. Numbers can also be infinite or not a number.
- **Never use text from a message** as a file name, a link to open, or something to run.
- **Give your fonts a default character.** MonoGame throws when a *SpriteFont* draws a character it does not have, and names can have any.
  Set *DefaultCharacter* in the .spritefont file.

## What nobody prevents
- **The host can cheat.** It decides everything, and sees every message. When it leaves, the player who is in the session longest takes over,
  whoever that is. Turn *HostOptions.KeepWhenHostLeaves* off if that is a problem.
- **Direct connections are open.** They are not encrypted, there is no password, and nobody proves who they are. Anyone on the way can read
  and change what is sent, and anyone who reaches the port can join while the session is joinable. Players see each other's IP addresses when
  one of them hosts, or is next to.
- **A bad host can still name one address on the internet**, or some on its players' own networks, as the next host. Their games then ask it to
  connect. That request says nothing about the player besides their IP address, but whoever answers it is treated as the host.
- **On Steam**, when a host crashes, Steam gives the lobby to one of the players. A bad one can keep it, and new players then end up with them.
  Those already playing are not affected.

Use Steam to play with strangers: it encrypts, hides IP addresses and proves who someone is. Use direct connections with people you trust.
