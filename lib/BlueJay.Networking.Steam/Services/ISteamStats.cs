namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// The player's stats and achievements. Both have to be set up on the Steamworks site first, names are the API names there
/// </summary>
/// <remarks>
/// Without Steam every read is empty and every change returns false. Changed stats stay on this computer until
/// <see cref="Store"/>; achievements are stored right away so Steam shows them.
/// </remarks>
public interface ISteamStats
{
  /// <summary>
  /// Reads a whole number stat
  /// </summary>
  /// <param name="name">The stat's API name</param>
  /// <returns>Will return the value, or 0 if there is no such stat</returns>
  int GetInt(string name);

  /// <summary>
  /// Reads a decimal stat
  /// </summary>
  /// <param name="name">The stat's API name</param>
  /// <returns>Will return the value, or 0 if there is no such stat</returns>
  float GetFloat(string name);

  /// <summary>
  /// Changes a whole number stat, call <see cref="Store"/> to keep it
  /// </summary>
  /// <param name="name">The stat's API name</param>
  /// <param name="value">The new value</param>
  /// <returns>Will return false if Steam refused, such as for a stat that does not exist or is a decimal</returns>
  bool Set(string name, int value);

  /// <summary>
  /// Changes a decimal stat, call <see cref="Store"/> to keep it
  /// </summary>
  /// <param name="name">The stat's API name</param>
  /// <param name="value">The new value</param>
  /// <returns>Will return false if Steam refused, such as for a stat that does not exist or is a whole number</returns>
  bool Set(string name, float value);

  /// <summary>
  /// Adds to a whole number stat, call <see cref="Store"/> to keep it
  /// </summary>
  /// <param name="name">The stat's API name</param>
  /// <param name="amount">How much to add</param>
  /// <returns>Will return false if Steam refused</returns>
  bool Add(string name, int amount = 1);

  /// <summary>
  /// Adds to a decimal stat, call <see cref="Store"/> to keep it
  /// </summary>
  /// <param name="name">The stat's API name</param>
  /// <param name="amount">How much to add</param>
  /// <returns>Will return false if Steam refused</returns>
  bool Add(string name, float amount);

  /// <summary>
  /// Sends changed stats to Steam, answered by <see cref="Events.SteamStatsStoredEvent"/>. Call it at moments such as the end of
  /// a level, Steam limits how often it can be used
  /// </summary>
  /// <returns>Will return false if Steam could not start storing</returns>
  bool Store();

  /// <summary>
  /// Reads every achievement of the game
  /// </summary>
  /// <returns>Will return the achievements, empty without Steam</returns>
  IReadOnlyList<SteamAchievement> GetAchievements();

  /// <summary>
  /// If the player has an achievement
  /// </summary>
  /// <param name="name">The achievement's API name</param>
  /// <returns>Will return false if it is locked or does not exist</returns>
  bool IsUnlocked(string name);

  /// <summary>
  /// Unlocks an achievement and stores it, along with any changed stats. Does nothing if the player already has it, so it can be
  /// called again safely. Answered by <see cref="Events.SteamAchievementStoredEvent"/>
  /// </summary>
  /// <param name="name">The achievement's API name</param>
  /// <returns>Will return true if the player has the achievement and nothing went wrong storing it</returns>
  bool Unlock(string name);

  /// <summary>
  /// Takes an achievement away again and stores that, meant for testing
  /// </summary>
  /// <param name="name">The achievement's API name</param>
  /// <returns>Will return false if Steam refused</returns>
  bool Clear(string name);

  /// <summary>
  /// Shows the player how far along a locked achievement is. Only shows it, keep the progress in a stat
  /// </summary>
  /// <param name="name">The achievement's API name</param>
  /// <param name="current">The progress so far, above 0 and below <paramref name="max"/></param>
  /// <param name="max">The progress needed</param>
  /// <returns>Will return false if nothing was shown: Steam refused, or the progress is not between the two</returns>
  bool ShowProgress(string name, int current, int max);

  /// <summary>
  /// Puts every stat back to its default and stores that, meant for testing. Cannot be undone
  /// </summary>
  /// <param name="achievementsToo">Take away every achievement as well</param>
  /// <returns>Will return false if Steam refused</returns>
  bool ResetAll(bool achievementsToo);
}
