# Steam Nuget Package
*BlueJay.Networking.Steam* connects a game to Steam. Steam's features are services you inject, and what Steam reports arrives as
events in the event queue. It works on 64-bit Windows, Linux and macOS.

::: warning
Only Windows has been tested against Steam so far.
:::

## Installation
```bash
  dotnet add package BlueJay.Networking.Steam
```

## Setup
Start Steam in *Program.cs*, before the game. Steam is then closed after the game is disposed.

```csharp
  using BlueJay.Networking.Steam;

  // 480 is Valve's test game, use your own app id
  using var steam = SteamSession.Start(new SteamOptions { AppId = 480 });
  if (steam.Status == SteamStatus.RestartRequired)
    return;

  using var game = new Game1(steam);
  game.Run();
```

Register the services in the game.

```csharp
  protected override void ConfigureServices(IServiceCollection serviceCollection)
  {
    serviceCollection.AddBlueJaySteam(_steam);
  }
```

Add the *SteamSystem* to every view that uses Steam. Without it the view gets no events from Steam.

```csharp
  protected override void ConfigureProvider(IServiceProvider serviceProvider)
  {
    serviceProvider.AddSystem<SteamSystem>();
  }
```

## SteamOptions
- **AppId**: The app id of the game
- **RestartThroughSteam**: Starts the game again through Steam when the player opened it directly. Off by default, turn it
on in released builds only

## Services
| Service | What it does |
| --- | --- |
| [ISteamSession](/api/steam/session) | The connection to Steam and who is playing |
| [ISteamStats](/api/steam/stats) | Stats and achievements |
| [ISteamFriends](/api/steam/friends) | Friends, avatars, rich presence and the overlay |
| [ISteamLeaderboards](/api/steam/leaderboards) | Finding leaderboards, uploading and downloading scores |
| [ISteamCloud](/api/steam/cloud) | Saves in the Steam Cloud |

Playing with others over Steam is on [its own page](/api/steam/networking).

## Without Steam
A game keeps running when Steam is not. Reading gives empty values, everything that does something returns false, and
nothing throws. Check *IsReady* on the session if you want to tell the player.

## Which view gets an event
- What Steam reports by itself, such as the overlay opening, goes to the current view
- The answer to something a view asked for goes to that view. If it is hidden, it gets the answer when it is shown again
