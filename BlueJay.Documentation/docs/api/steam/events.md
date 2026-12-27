# Steam Events
A view gets these when it has the *SteamSystem*.

## From Steam
These go to the current view.

| Event | Sent when | Values |
| --- | --- | --- |
| SteamOverlayEvent | The overlay opens or closes | *Active* |
| SteamConnectionEvent | Steam goes online or offline | *Connected* |
| SteamShutdownEvent | The player closes Steam | |
| SteamErrorEvent | Something in Steam's code threw | *Exception* |
| SteamStatsStoredEvent | Storing stats ended | *Success*, *Error* |
| SteamAchievementStoredEvent | An achievement was unlocked or its progress shown | *Name*, *IsUnlocked*, *CurrentProgress*, *MaxProgress* |
| SteamFriendChangedEvent | A friend changed, also sent for some other users | *Friend* |
| SteamJoinRequestedEvent | The player joins a friend from the friends list | *FriendId*, *Connect* |

## Answers
These go to the view that asked.

| Event | Answers | Values |
| --- | --- | --- |
| SteamAvatarLoadedEvent | RequestAvatar | *Success*, *UserId*, *Size*, *Texture* |
| SteamLeaderboardFoundEvent | Find, FindOrCreate | *Success*, *Name*, *Leaderboard* |
| SteamScoreUploadedEvent | Upload | *Success*, *Leaderboard*, *Score*, *Changed*, *Rank*, *PreviousRank* |
| SteamLeaderboardEntriesEvent | DownloadTop, DownloadAroundPlayer, DownloadFriends | *Success*, *Leaderboard*, *Range*, *Entries*, *TotalEntries* |
