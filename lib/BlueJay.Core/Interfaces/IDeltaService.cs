namespace BlueJay.Core.Interfaces
{
  /// <summary>
  /// Delta service to keep track of the current ticks delta value
  /// </summary>
  public interface IDeltaService
  {
    /// <summary>
    /// The current delta for each frame in milliseconds, including the fraction of a millisecond
    /// </summary>
    float Delta { get; }

    /// <summary>
    /// The current delta in seconds for each frame
    /// </summary>
    double DeltaSeconds { get; }
  }
}
