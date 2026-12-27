using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// Steam's stats and achievements, only to be used while Steam is available. Facepunch's class is static, this lets tests
/// replace it. The members do what their namesakes on <see cref="ISteamStats"/> do, without storing
/// </summary>
internal interface ISteamStatsApi
{
  /// <inheritdoc cref="ISteamStats.GetInt" />
  int GetInt(string name);

  /// <inheritdoc cref="ISteamStats.GetFloat" />
  float GetFloat(string name);

  /// <inheritdoc cref="ISteamStats.Set(string, int)" />
  bool Set(string name, int value);

  /// <inheritdoc cref="ISteamStats.Set(string, float)" />
  bool Set(string name, float value);

  /// <inheritdoc cref="ISteamStats.Store" />
  bool Store();

  /// <inheritdoc cref="ISteamStats.GetAchievements" />
  IReadOnlyList<SteamAchievement> GetAchievements();

  /// <inheritdoc cref="ISteamStats.IsUnlocked" />
  bool IsUnlocked(string name);

  /// <summary>
  /// Unlocks an achievement without storing it
  /// </summary>
  bool Unlock(string name);

  /// <summary>
  /// Takes an achievement away without storing that
  /// </summary>
  bool Clear(string name);

  /// <inheritdoc cref="ISteamStats.ShowProgress" />
  bool ShowProgress(string name, int current, int max);

  /// <summary>
  /// Puts every stat back to its default without storing that
  /// </summary>
  bool ResetAll(bool achievementsToo);
}
