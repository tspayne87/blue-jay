# ISteamLeaderboards Interface
Every method asks Steam and is answered by an event. Find a leaderboard first, the other methods need it.

```csharp
  leaderboards.Find("High Scores");

  serviceProvider.AddEventListener<SteamLeaderboardFoundEvent>(evt =>
  {
    if (evt.Success)
      leaderboards.DownloadTop(evt.Leaderboard, 10);
    return true;
  });

  serviceProvider.AddEventListener<SteamLeaderboardEntriesEvent>(evt =>
  {
    foreach (var entry in evt.Entries)
      Console.WriteLine($"{entry.Rank}. {entry.UserName}: {entry.Score}");
    return true;
  });
```

## Find
Answered by *SteamLeaderboardFoundEvent*. *FindOrCreate* makes the leaderboard when there is none.

```csharp
    bool Find(string name);
    bool FindOrCreate(string name, SteamLeaderboardSort sort,
      SteamLeaderboardDisplay display = SteamLeaderboardDisplay.Number);
```

## Upload
Answered by *SteamScoreUploadedEvent*. The player's old score is kept when it is better, unless *keepBest* is false. Check
*Changed* to see if the score counted: when Steam refuses a score, *Success* is still true. Steam limits how often scores
can be uploaded.

```csharp
    bool Upload(SteamLeaderboard leaderboard, int score, bool keepBest = true);
```

## Download
Answered by *SteamLeaderboardEntriesEvent*. Around the player and for friends, a failed download can look the same as there
being no entries.

```csharp
    bool DownloadTop(SteamLeaderboard leaderboard, int count = 10, int firstRank = 1);
    bool DownloadAroundPlayer(SteamLeaderboard leaderboard, int above = 5, int below = 5);
    bool DownloadFriends(SteamLeaderboard leaderboard);
```

## Following one leaderboard
The leaderboard is the target of its upload and download events, so a listener can hear only that one.

```csharp
  serviceProvider.AddEventListener<SteamLeaderboardEntriesEvent>(callback, leaderboard);
```
