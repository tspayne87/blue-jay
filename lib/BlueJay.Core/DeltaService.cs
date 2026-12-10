using BlueJay.Core.Interfaces;

namespace BlueJay.Core
{
  /// <summary>
  /// Delta service to keep track of the current ticks delta value
  /// </summary>
  public class DeltaService : IDeltaService
  {
    /// <summary>
    /// The current delta for each frame
    /// </summary>
    public int Delta { get; set; }

    /// <summary>
    /// The current delta in seconds for each frame
    /// </summary>
    public double DeltaSeconds { get; set; }

    /// <summary>
    /// The fraction of a millisecond that did not fit into the last whole millisecond <see cref="Delta"/>
    /// </summary>
    private double _remainder;

    /// <summary>
    /// Advances the delta to the time that has elapsed since the last frame
    /// </summary>
    /// <remarks>
    /// <see cref="Delta"/> is a whole number of milliseconds, the fraction left over is carried into the next frame so
    /// that the deltas add up to the real elapsed time and millisecond timers do not drift.
    /// </remarks>
    /// <param name="elapsed">The time elapsed since the last frame</param>
    public void Advance(TimeSpan elapsed)
    {
      var milliseconds = elapsed.TotalMilliseconds + _remainder;
      var whole = Math.Floor(milliseconds);
      _remainder = milliseconds - whole;

      Delta = (int)whole;
      DeltaSeconds = elapsed.TotalSeconds;
    }
  }
}
