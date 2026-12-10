using BlueJay.Core.Interfaces;

namespace BlueJay.Core
{
  /// <summary>
  /// Delta service to keep track of the current ticks delta value
  /// </summary>
  public class DeltaService : IDeltaService
  {
    /// <summary>
    /// The current delta for each frame in milliseconds, including the fraction of a millisecond
    /// </summary>
    public float Delta { get; set; }

    /// <summary>
    /// The current delta in seconds for each frame
    /// </summary>
    public double DeltaSeconds { get; set; }

    /// <summary>
    /// Advances the delta to the time that has elapsed since the last frame
    /// </summary>
    /// <param name="elapsed">The time elapsed since the last frame</param>
    public void Advance(TimeSpan elapsed)
    {
      Delta = (float)elapsed.TotalMilliseconds;
      DeltaSeconds = elapsed.TotalSeconds;
    }
  }
}
