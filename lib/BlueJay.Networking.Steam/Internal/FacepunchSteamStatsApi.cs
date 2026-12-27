using BlueJay.Networking.Steam.Services;
using Steamworks;
using Steamworks.Data;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// Steam's stats and achievements through Facepunch.Steamworks
/// </summary>
internal sealed class FacepunchSteamStatsApi : ISteamStatsApi
{
  /// <inheritdoc />
  public int GetInt(string name) => SteamUserStats.GetStatInt(name);

  /// <inheritdoc />
  public float GetFloat(string name) => SteamUserStats.GetStatFloat(name);

  /// <inheritdoc />
  public bool Set(string name, int value) => SteamUserStats.SetStat(name, value);

  /// <inheritdoc />
  public bool Set(string name, float value) => SteamUserStats.SetStat(name, value);

  /// <inheritdoc />
  public bool Store() => SteamUserStats.StoreStats();

  /// <inheritdoc />
  public IReadOnlyList<SteamAchievement> GetAchievements()
  {
    var achievements = new List<SteamAchievement>();
    foreach (var x in SteamUserStats.Achievements)
    {
      // Steam gives the start of 1970 when it does not know the time
      var time = x.UnlockTime;
      achievements.Add(new SteamAchievement(x.Identifier, x.Name, x.Description, x.State, time > DateTime.UnixEpoch ? time : null));
    }
    return achievements;
  }

  /// <inheritdoc />
  public bool IsUnlocked(string name) => new Achievement(name).State;

  /// <inheritdoc />
  public bool Unlock(string name) => new Achievement(name).Trigger(apply: false);

  /// <inheritdoc />
  public bool Clear(string name) => new Achievement(name).Clear();

  /// <inheritdoc />
  public bool ShowProgress(string name, int current, int max) => SteamUserStats.IndicateAchievementProgress(name, current, max);

  /// <inheritdoc />
  public bool ResetAll(bool achievementsToo) => SteamUserStats.ResetAll(achievementsToo);
}
