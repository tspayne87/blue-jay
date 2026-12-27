using BlueJay.Networking.Steam.Events;
using BlueJay.Networking.Steam.Internal;
using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Stands in for Steam's stats: "Wins" is a whole number, "Distance" a decimal, "FIRST" and "SECOND" are achievements
/// </summary>
internal sealed class FakeSteamStats : ISteamStatsApi
{
  public readonly Dictionary<string, int> Ints = new() { ["Wins"] = 0 };
  public readonly Dictionary<string, float> Floats = new() { ["Distance"] = 0 };
  public readonly Dictionary<string, bool> Achievements = new() { ["FIRST"] = false, ["SECOND"] = false };
  public readonly List<string> Unstored = new();
  public readonly List<string> Shown = new();
  public bool StoreWorks = true;
  public int Calls, Stores;

  /// <summary>
  /// When set, storing answers through the client's callbacks like Steam does
  /// </summary>
  public FakeSteamClient? Client;

  public int GetInt(string name) => Call(Ints.GetValueOrDefault(name));
  public float GetFloat(string name) => Call(Floats.GetValueOrDefault(name));
  public bool Set(string name, int value) => Call(Ints.ContainsKey(name)) && (Ints[name] = value) == value;
  public bool Set(string name, float value) => Call(Floats.ContainsKey(name)) && (Floats[name] = value) == value;
  public IReadOnlyList<SteamAchievement> GetAchievements()
    => Call(Achievements.Select(x => new SteamAchievement(x.Key, x.Key, "", x.Value, null)).ToList());
  public bool IsUnlocked(string name) => Call(Achievements.GetValueOrDefault(name));
  public bool ResetAll(bool achievementsToo) => Call(true);

  public bool Unlock(string name) => Change(name, true);
  public bool Clear(string name) => Change(name, false);

  public bool ShowProgress(string name, int current, int max)
  {
    Shown.Add($"{name} {current}/{max}");
    return Call(true);
  }

  public bool Store()
  {
    ++Stores;
    if (!StoreWorks)
      return Call(false);
    var unlocked = Unstored.Where(x => Achievements[x]).ToArray();
    Unstored.Clear();
    Client?.Waiting.Enqueue(x => x.RaiseEvent(new SteamStatsStoredEvent(null)));
    foreach (var name in unlocked)
      Client?.Waiting.Enqueue(x => x.RaiseEvent(new SteamAchievementStoredEvent(name, 0, 0)));
    return Call(true);
  }

  private bool Change(string name, bool unlocked)
  {
    if (!Achievements.ContainsKey(name))
      return Call(false);
    Achievements[name] = unlocked;
    Unstored.Add(name);
    return Call(true);
  }

  private T Call<T>(T result)
  {
    ++Calls;
    return result;
  }
}
