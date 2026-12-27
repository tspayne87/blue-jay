namespace BlueJay.Networking.Steam.Events;

/// <summary>
/// Sent when Steam has stored an unlocked achievement, or shown the progress of one
/// </summary>
/// <param name="name">The achievement's API name</param>
/// <param name="current">The progress shown, 0 when it was unlocked</param>
/// <param name="max">The progress needed, 0 when it was unlocked</param>
public sealed class SteamAchievementStoredEvent(string name, int current, int max)
{
  /// <summary>
  /// The achievement's API name, the one set on the Steamworks site
  /// </summary>
  public string Name { get; } = name;

  /// <summary>
  /// If the achievement was unlocked, false when only its progress was shown
  /// </summary>
  public bool IsUnlocked => CurrentProgress == 0 && MaxProgress == 0;

  /// <summary>
  /// The progress shown, 0 when the achievement was unlocked
  /// </summary>
  public int CurrentProgress { get; } = current;

  /// <summary>
  /// The progress needed, 0 when the achievement was unlocked
  /// </summary>
  public int MaxProgress { get; } = max;
}
