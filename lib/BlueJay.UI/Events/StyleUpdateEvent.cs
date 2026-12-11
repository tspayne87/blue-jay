using BlueJay.Component.System.Interfaces;

namespace BlueJay.UI.Events
{
  /// <summary>
  /// Style update event that is meant to process a new texture based on style changes
  /// </summary>
  internal class StyleUpdateEvent
  {
    /// <summary>
    /// The entity we are currently processing
    /// </summary>
    public IEntity Entity { get; private set; }

    /// <summary>
    /// If this update was caused by the hover state changing rather than the bounds changing
    /// </summary>
    public bool HoverChanged { get; private set; }

    /// <summary>
    /// Constructor to build out the entity
    /// </summary>
    /// <param name="entity">The entity we are processing</param>
    /// <param name="hoverChanged">If this update was caused by the hover state changing</param>
    public StyleUpdateEvent(IEntity entity, bool hoverChanged = false)
    {
      Entity = entity;
      HoverChanged = hoverChanged;
    }
  }
}
