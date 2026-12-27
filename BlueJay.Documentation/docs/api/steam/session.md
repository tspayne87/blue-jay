# ISteamSession Interface
The connection to Steam, the same one in every view.

## Status
- **Ready**: Steam can be used
- **RestartRequired**: Steam is starting the game again, exit now
- **Failed**: Steam could not be reached, *StatusMessage* says why
- **Closed**: The connection ended, such as when the player closed Steam

## IsReady
If the status is *Ready*

## StatusMessage
Why Steam is not available, null when it is

## AppId
The app id the session was started with

## UserId
The Steam id of the player

## UserName
The display name of the player

## Language
The language the player chose for the game in Steam

## IsConnected
If Steam is online. Steam can be used while it is offline

## IsOverlayActive
If the overlay is open right now
