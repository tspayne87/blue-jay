# INetworkDirectory Interface
Finds sessions and invites others. Only [Steam](/api/steam/networking) can do this. With direct connections players type an address.

## Connectors
The names of the connectors that work right now, such as *steam* and *udp*. Use it to show the buttons that make sense

## Search
Looks for public sessions, answered by *SessionsFoundEvent*, also when there are none. Returns false when no connector can search

```csharp
  serviceProvider.AddEventListener<SessionsFoundEvent>(evt =>
  {
    foreach (var session in evt.Sessions)
      Console.WriteLine($"{session.Name}: {session.Players} of {session.MaxPlayers}");
    return true;
  });
  directory.Search();
```

## IsSearching
If a search is still going on

## OpenInvite
Lets the player pick friends to invite to the current session. Returns false without a session, or when it is not on Steam

## LaunchAddress
The session to join when an invite started the game, null otherwise. Check it once at the start

```csharp
  if (directory.LaunchAddress is { } address && peer.Join(address))
    serviceProvider.SetStartView<LobbyView>();
  else
    serviceProvider.SetStartView<TitleView>();
```

## Accepting an invite
*InviteAcceptedEvent* arrives when the player accepts an invite while the game runs. That can be at any time, also during another
session. In a view without the *NetworkSystem* it waits for the next view that has it.

```csharp
  serviceProvider.AddEventListener<InviteAcceptedEvent>(evt =>
  {
    if (peer.Address == evt.Address)
      return true;
    peer.Leave();
    peer.Join(evt.Address);
    return true;
  });
```

## SessionVisibility
Set with *HostOptions.Visibility*. Direct connections ignore it.
- **Friends**: Friends can join from their friends list. This is the default
- **Private**: Only players who are invited, or know the address
- **Public**: Everyone, with *Search*
