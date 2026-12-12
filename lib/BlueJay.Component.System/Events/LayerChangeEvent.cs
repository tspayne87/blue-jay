namespace BlueJay.Component.System.Events
{
  /// <summary>
  /// Raised right away, with the entity as the target, when an entity is added to a layer, moved to another layer or
  /// removed from its layer. Only raised when something listens for it
  /// </summary>
  public sealed class LayerChangeEvent
  {
    /// <summary>
    /// The layer the entity was in, null when it was not in one
    /// </summary>
    public string? Previous { get; set; }

    /// <summary>
    /// The layer the entity is in now, null when it was removed
    /// </summary>
    public string? Current { get; set; }

    /// <summary>
    /// Constructor to build out the event
    /// </summary>
    /// <param name="previous">The layer the entity was in, null when it was not in one</param>
    /// <param name="current">The layer the entity is in now, null when it was removed</param>
    public LayerChangeEvent(string? previous, string? current)
    {
      Previous = previous;
      Current = current;
    }
  }
}
