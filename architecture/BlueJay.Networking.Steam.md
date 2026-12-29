# BlueJay Networking Steam
Connects a game to Steam: Steam features as services, Steam callbacks as events. It is built on `BlueJay.Steam.Facepunch`. It has the session, the system that runs callbacks, the request helper, stats and achievements, friends with the overlay, leaderboards, cloud saves, and the Steam connector of `BlueJay.Networking` with lobbies and invites, which is described in `BlueJay.Networking.md`. Steam Input, Workshop and purchases are not wrapped; a game can use the `Steamworks` classes for those directly.

## Using it
- **Program.cs** starts Steam before the game: `using var steam = SteamSession.Start(new SteamOptions { AppId = 480 });`. Exit when `Status` is `RestartRequired`. Create the game after it, so the game is disposed first and Steam last.
- **ConfigureServices** registers it: `AddBlueJaySteam(steam)`. The session is registered as an instance, so the service provider does not dispose it.
- **Each view** that uses Steam adds `SteamSystem`.

`SteamSession.Start` is the only static entry point. `ConfigureServices` runs after the graphics device exists, which is too late for Steam to ask for a restart without a window showing. The overlay is not the reason: in a test on Windows it attached either way.

## The session
`ISteamSession` is shared by every view: status, app id, user, language, `IsConnected` and `IsOverlayActive`.
- **No Steam is a normal state.** A failed start gives `Failed` and a `StatusMessage`. The values are empty and nothing throws. Starting a second session while one runs does throw, as that is a mistake in the code.
- **Closed.** When the player closes Steam the status becomes `Closed`. Overlay and connection are reported as gone first, so a game paused for the overlay continues, then `SteamShutdownEvent` is sent.
- `RestartThroughSteam` is off by default. Turn it on for released builds only.

## Events
`SteamOverlayEvent`, `SteamConnectionEvent`, `SteamShutdownEvent` and `SteamErrorEvent`. Overlay and connection are only sent when they change.
- `SteamSystem` gives the session its view's queue while callbacks run, so callbacks go to the view that is current. Hidden views get no copies; read the session's values when a view is shown.
- A network connection also runs callbacks in frames where no `SteamSystem` did. Events from those wait for the next view that has one.
- Callbacks only queue events. Listeners run in the next frame, where their exceptions are not swallowed by Facepunch.
- `SteamErrorEvent` carries exceptions Facepunch would otherwise drop.

## Stats and achievements
Inject `ISteamStats`. Stats and achievements have to be set up on the Steamworks site first, and are named by their API names. They can be read as soon as the session has started.
- **Stats** change on this computer first: `Set` and `Add`, then `Store` at moments such as the end of a level, as Steam limits how often it can be used. A stat is either whole or decimal, using the other kind is refused.
- **Achievements** are stored right away, so Steam shows them. That also stores changed stats. `Unlock` does nothing for one the player has, so it is safe to call again.
- **`ShowProgress`** only shows a popup. The progress itself belongs in a stat.
- **Events:** `SteamStatsStoredEvent` answers every store, with Steam's error name if it failed. `SteamAchievementStoredEvent` follows for an unlocked achievement (`IsUnlocked`), and is also sent for shown progress.
- `Clear` and `ResetAll` are for testing. Achievement icons are not available yet.

`ISteamStats` is a singleton, unlike services that make requests: it keeps nothing per view, and its events are callbacks that go to the current view.

## Friends and the overlay
Inject `ISteamFriends`. It is scoped: each view has its own, holding the avatars that view loaded.
- **Reading:** `GetFriends` and `GetUser` give `SteamFriend` records, copies that do not change. `SteamFriendChangedEvent` brings the new one. Steam also sends it for users who are not friends.
- **Avatars:** `RequestAvatar` is answered by `SteamAvatarLoadedEvent`. The texture is made on the game thread with alpha multiplied in, like content textures, and kept for the view. Asking again does not load it again. A failed one can be asked for again.
- **Ownership:** avatars are disposed with the view, so do not dispose them or hand them to another view. Closing Steam does not remove loaded ones.
- **Overlay:** the `Open` methods return false when the overlay is not available, which includes about the first second after starting. Opening shows up as `SteamOverlayEvent`; pause the game on that, as the player can open it at any time. `IsOverlayAvailable` is about being able to open it, `ISteamSession.IsOverlayActive` about it being open. Facepunch names the first one `IsOverlayOpened`, which is misleading: it is true before anything was opened.
- **Joining:** set the rich presence key "connect" to let friends join. `SteamJoinRequestedEvent` brings a friend's value when the player joins from the friends list. It comes from another computer, so check it. If the game is not running, Steam puts the value on the command line instead. Lobby invites are separate and handled by the network, see `INetworkDirectory`.

## Leaderboards
Inject `ISteamLeaderboards`, scoped like `ISteamFriends`. Every call is a request answered by an event.
- **Find first.** `Find` or `FindOrCreate` is answered by `SteamLeaderboardFoundEvent` with a `SteamLeaderboard`, which the other calls take. Finding a name again in the same view gives the same object, and other views can use it too.
- **Follow one leaderboard.** The leaderboard is the target of its events, so `AddEventListener<SteamLeaderboardEntriesEvent>(callback, leaderboard)` hears only that one. A listener without a target hears all of them.
- **Upload** keeps the player's better score unless `keepBest` is false. Steam limits how often scores can be uploaded.
- **Download** by rank (`DownloadTop`), around the player, or for friends. Around the player gives nothing when they have no score yet.
- **What Facepunch does not tell.** It gives the same answer for a failed download and for no entries. `Success` is false when a rank that exists came back empty; around the player and for friends it cannot be known. It also drops Steam's refusal of an upload, such as for a leaderboard that only takes scores from a server: that shows as `Success` with `Changed` false.
- Downloads wait until Steam knows every user's name. Facepunch sets no time limit on that.
- Extra details per score are not covered.

## Cloud saves
Inject `ISteamCloud`, a singleton. Its files are on this computer and Steam syncs them around the game's run, so calls are answered right away and there are no events.
- **Set it up first.** The space and number of files are set on the Steamworks site. Without that, writes are refused.
- **Check what `Write` returns.** It is false when there is no space, and the old save is then kept. Empty data is refused too, as Facepunch reads an empty file the same as a missing one.
- **Names** can have folders, separated by /. Do not let two differ only in case: on Windows, Steam found a file under a different case.
- **Cloud turned off by the player:** files still work but stay on this computer. `IsEnabled` tells.
- **Without Steam** nothing is saved. `BlueJay.Networking.Steam` does not write files elsewhere, so a game that also runs without Steam does that itself.
- `Delete` also removes the file from the player's other computers.
- Calls run on the game thread, so save large files at a moment when a short stop does not show.

## Adding callbacks
`FacepunchSteamClientApi` subscribes to Facepunch's static events once. A callback that changes nothing in the session is made into its event there and raised through `EventReceived`; the session sends it to the current view.

## Requests
Feature services make their requests through `SteamRequests` (internal, one per view). Facepunch's requests are tasks and many finish on a thread pool thread, while the event queue is for the game thread only. The helper posts the end of each task to the session, and `SteamSystem` finishes it on the game thread.
- A request ends once: completed, or failed when it threw or Steam closed before answering.
- The answer goes to the view that asked. A hidden view gets it when it is shown again, a disposed view never does.
- Without Steam, `Run` returns false and calls nothing.

## Testing
Facepunch's classes are static, so they are only used through internal interfaces (`ISteamClientApi`, `ISteamStatsApi`, `ISteamFriendsApi`, `ISteamLeaderboardsApi`, `ISteamCloudApi`, `ISteamLobbyApi`, `ISteamSocketsApi`), which the tests replace with fakes. New feature services should do the same. The fakes do not cover Facepunch itself: check new features once with the Steam client open.

## Sample
`SteamView` in `BlueJay.Shared` uses every service, reached from the title screen. The shared code is also for the Android and iOS apps, which have no Steam, so its Steam parts are behind the `STEAM` constant that only `BlueJay.App` sets. It runs as Valve's test game, app 480. The zones sample uses the same constant for playing over Steam. The save button of `SteamView` leaves a small file in the player's cloud space of that game.

## Rules
- Use everything from the game thread.
- A project between this library and a game must set `<IsRidAgnostic>false</IsRidAgnostic>`, see `BlueJay.Steam.Facepunch.md`.
- On Linux and macOS, development runs probably need a `steam_appid.txt` next to the game, not yet tested.
