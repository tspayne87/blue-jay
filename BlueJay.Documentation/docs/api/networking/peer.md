# INetworkPeer Interface
The local player's side of the network, the same one in every view. Use it from the game thread. Problems with the network never
throw: a call that cannot start returns false, and the rest arrives as [events](/api/networking/events).

## State
- **Offline**: Not in a session
- **Starting**: Setting up a session to host
- **Joining**: Connecting to a host
- **Hosting**: Hosting a session
- **Joined**: In a session someone else hosts
- **ChangingHost**: The host is gone and another player takes over

## IsHost
If this player decides what happens, also true without a session. It can change, so do not store it

## Players
Everyone in the session, only the local player without one

## LocalPlayer
The player on this computer. Another object for each session

## HostPlayer
The player hosting the session

## Address
What others need to join, null when offline or still starting. It can change with the host

## PlayerName
The local player's name. A change during a session is used from the next one on

## Host
Starts a session. Returns false if there already is one, or no connector is available

```csharp
  _peer.Host(new HostOptions { Name = "Ann's game", MaxPlayers = 4, Connector = "steam" });
```

- **Name**: What others see when searching
- **MaxPlayers**: The most players with the host, 4 by default
- **Connector**: *udp* for direct connections or *steam*. When null the first that is available
- **Visibility**: Who can find it, see [INetworkDirectory](/api/networking/directory)
- **KeepWhenHostLeaves**: If another player takes over when the host leaves, true by default

## Join
Joins a session by its address

## Leave
Leaves the session at once. What was sent before still gets about a second to arrive

## SetReady
Says if the local player is ready, which everyone sees on *NetworkPlayer.IsReady*

## Kick
Removes a player, only on the host

## SetJoinable
Lets others join or not, only on the host. Players who are already in stay

## IsJoinable
If others can join

## GetPing
How long a message takes to a player and back in milliseconds, null if not known. A client only knows this for the host

## IsReceiving
If what comes in is handled. Off, everything waits in order

## Changing views
Turn *IsReceiving* off when a view is left, and on in the first update of the next. What comes in between then goes to the new view.
In *Enter* is too early when a message changes the view, as the old view is still handling what came in.

```csharp
  public abstract class NetworkView : View
  {
    private readonly INetworkPeer _peer;

    protected NetworkView(INetworkPeer peer)
    {
      _peer = peer;
    }

    protected override void ConfigureProvider(IServiceProvider serviceProvider)
    {
      serviceProvider.AddSystem<NetworkSystem>();
    }

    public override void Leave() => _peer.IsReceiving = false;

    public override void Update()
    {
      _peer.IsReceiving = true;
      base.Update();
    }
  }
```

Do not leave it off for more than a few seconds: joining is given up after 10. Every view that has the *NetworkSystem* should do this,
the title too, or nothing arrives there after coming back.

## NetworkPlayer
The same player is the same object for as long as they are in the session.
- **Id**: The same on every computer
- **Name**: Any name, also one that is taken, or with characters your font does not have
- **IsReady**, **IsHost**, **IsLocal**
