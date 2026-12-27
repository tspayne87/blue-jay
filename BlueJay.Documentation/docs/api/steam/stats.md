# ISteamStats Interface
Stats and achievements. They have to be set up on the Steamworks site first, and are named by their API names.

```csharp
  public class LevelEndListener : EventListener<LevelEndEvent>
  {
    private readonly ISteamStats _stats;

    public LevelEndListener(ISteamStats stats)
    {
      _stats = stats;
    }

    public override void Process(IEvent<LevelEndEvent> evt)
    {
      _stats.Add("NumGames");
      _stats.Store();
      _stats.Unlock("ACH_WIN_ONE_GAME");
    }
  }
```

## Stats
A stat is either whole or decimal, using the other kind returns false. Changes stay on this computer until they are stored.

```csharp
    int GetInt(string name);
    float GetFloat(string name);
    bool Set(string name, int value);
    bool Set(string name, float value);
    bool Add(string name, int amount = 1);
    bool Add(string name, float amount);
```

## Store
Sends the changed stats to Steam, answered by *SteamStatsStoredEvent*. Steam limits how often this can be done, so use it
at moments like the end of a level.

```csharp
    bool Store();
```

## Achievements
*Unlock* stores right away so that Steam shows it, and does nothing if the player already has the achievement.
*ShowProgress* only shows a popup, keep the progress itself in a stat.

```csharp
    IReadOnlyList<SteamAchievement> GetAchievements();
    bool IsUnlocked(string name);
    bool Unlock(string name);
    bool ShowProgress(string name, int current, int max);
```

## Testing
Takes achievements and stats away again, do not use these in a released game.

```csharp
    bool Clear(string name);
    bool ResetAll(bool achievementsToo);
```
