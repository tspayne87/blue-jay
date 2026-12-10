namespace BlueJay.Events.Interfaces
{
  /// <summary>
  /// The frame loop side of the event queue, only the framework drives it through <see cref="IEventProcessor"/>
  /// </summary>
  /// <remarks>
  /// Kept off <see cref="IEventQueue"/> so game code that dispatches and listens can not run the queue by accident.
  /// </remarks>
  internal interface IEventLoop
  {
    /// <summary>
    /// Helper method to process the current queue
    /// </summary>
    void Update();

    /// <summary>
    /// Handle the draw event for the event queue
    /// </summary>
    void Draw();

    /// <summary>
    /// Handle the activate event for the event queue
    /// </summary>
    void Activate();

    /// <summary>
    /// Handle the deactivate event for the event queue
    /// </summary>
    void Deactivate();

    /// <summary>
    /// Handle the exit event for the event queue
    /// </summary>
    void Exit();

    /// <summary>
    /// Helper method to push whatever is in the defered queue into the current queue
    /// </summary>
    void Tick(bool excludeUpdate = false);
  }
}
