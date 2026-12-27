using BlueJay.Networking.Steam.Internal;

namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// The player's stats and achievements, does nothing while Steam is not available
/// </summary>
internal sealed class SteamStats : ISteamStats
{
  /// <summary>
  /// The connection to Steam
  /// </summary>
  private readonly ISteamSession _session;

  /// <summary>
  /// Steam's stats
  /// </summary>
  private readonly ISteamStatsApi _stats;

  /// <summary>
  /// Constructor to inject the connection and Steam's stats
  /// </summary>
  /// <param name="session">The connection to Steam</param>
  /// <param name="stats">Steam's stats</param>
  public SteamStats(ISteamSession session, ISteamStatsApi stats)
  {
    _session = session;
    _stats = stats;
  }

  /// <inheritdoc />
  public int GetInt(string name) => CanUse(name) ? _stats.GetInt(name) : 0;

  /// <inheritdoc />
  public float GetFloat(string name) => CanUse(name) ? _stats.GetFloat(name) : 0;

  /// <inheritdoc />
  public bool Set(string name, int value) => CanUse(name) && _stats.Set(name, value);

  /// <inheritdoc />
  public bool Set(string name, float value) => CanUse(name) && _stats.Set(name, value);

  /// <inheritdoc />
  public bool Add(string name, int amount = 1) => CanUse(name) && _stats.Set(name, _stats.GetInt(name) + amount);

  /// <inheritdoc />
  public bool Add(string name, float amount) => CanUse(name) && _stats.Set(name, _stats.GetFloat(name) + amount);

  /// <inheritdoc />
  public bool Store() => _session.IsReady && _stats.Store();

  /// <inheritdoc />
  public IReadOnlyList<SteamAchievement> GetAchievements() => _session.IsReady ? _stats.GetAchievements() : [];

  /// <inheritdoc />
  public bool IsUnlocked(string name) => CanUse(name) && _stats.IsUnlocked(name);

  /// <inheritdoc />
  public bool Unlock(string name)
  {
    if (!CanUse(name))
      return false;
    return _stats.IsUnlocked(name) || (_stats.Unlock(name) && _stats.Store());
  }

  /// <inheritdoc />
  public bool Clear(string name) => CanUse(name) && _stats.Clear(name) && _stats.Store();

  /// <inheritdoc />
  public bool ShowProgress(string name, int current, int max)
    => CanUse(name) && current > 0 && current < max && _stats.ShowProgress(name, current, max);

  /// <inheritdoc />
  public bool ResetAll(bool achievementsToo) => _session.IsReady && _stats.ResetAll(achievementsToo) && _stats.Store();

  /// <summary>
  /// Checks a name and if Steam is available. A missing name is a mistake in the game, so it throws with or without Steam
  /// </summary>
  private bool CanUse(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return _session.IsReady;
  }
}
