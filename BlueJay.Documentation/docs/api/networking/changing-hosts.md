# When the host leaves
Another player becomes the host and the session goes on, in the lobby and during a match. Ids, names and ready states stay. The next
host is the player who has been there longest and can be reached.

Everyone gets *PlayerLeftEvent* for the old host, then *HostChangedEvent*.

- **The host leaves or closes the game.** It hands the session over, which takes up to 1.5 seconds and goes on after *Leave*. Nothing
is lost if everyone answers in time.
- **The host vanishes**, such as a crash or a lost connection. The others notice after a while, about 10 seconds with direct
connections. The last messages can be lost, or have reached only some players.

During the change *State* is *ChangingHost*. Messages can still be dispatched and are sent afterwards, *ToHost* to the new host.

## What the game has to do
- Keep everything the host needs to know on every player.
- When *IsHost* is true in *HostChangedEvent*, send everyone the current state.
- Check *IsHost* when it is needed, never store it.
- Have the *NetworkSystem* in the view players go to after leaving.

```csharp
  serviceProvider.AddEventListener<HostChangedEvent>(evt =>
  {
    if (peer.IsHost)
      queue.DispatchEventNow(NetworkMessage.ToEveryone(board.GetState()));
    return true;
  });
```

## Turning it off
When only the host knows something the game needs, such as a hidden deck, end the session with it. The others then get *PeerEndedEvent*
with *HostLeft*.

```csharp
  _peer.Host(new HostOptions { KeepWhenHostLeaves = false });
```

## When it does not work
A player who cannot reach the new host in 10 seconds gets *PeerEndedEvent* with *HostLeft*. That is common for direct connections over
the internet, where the new host's router blocks the others.
