namespace BlueJay.Component.System.Events
{
  /// <summary>
  /// Raised right away, with the entity as the target, when an entity is shown or hidden by changing
  /// <see cref="Interfaces.IEntity.Active"/>. Only raised when something listens for it
  /// </summary>
  public sealed class ActiveChangeEvent
  {
    /// <summary>
    /// If the entity is active now
    /// </summary>
    public bool Active { get; set; }

    /// <summary>
    /// Constructor to build out the event
    /// </summary>
    /// <param name="active">If the entity is active now</param>
    public ActiveChangeEvent(bool active)
    {
      Active = active;
    }
  }
}
