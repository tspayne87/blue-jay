using BlueJay.Events.Interfaces;
using System;

namespace BlueJay.Events
{
  /// <summary>
  /// Event listener class that will implement the basic process method that will call the abstracted process
  /// method on the inherted object so that we can keep type consistancy
  /// </summary>
  /// <typeparam name="T">The event that has been triggered</typeparam>
  public abstract class EventListener<T> : IEventListener<T>
  {
    /// <summary>
    /// The target this listener is limited to, see <see cref="ShouldProcess(IEvent{T})"/>
    /// </summary>
    private object? _processTarget;

    /// <summary>
    /// Whether this listener only receives events dispatched to <see cref="ProcessTarget"/>
    /// </summary>
    private bool _filterByTarget;

    /// <summary>
    /// The target this listener is limited to. Setting a target limits the listener to events dispatched to it,
    /// setting null removes the limit so every event is received.
    /// </summary>
    public object? ProcessTarget
    {
      get => _processTarget;
      protected set
      {
        _processTarget = value;
        _filterByTarget = value != null;
      }
    }

    /// <summary>
    /// Limits the listener to events dispatched to exactly this target, where null means only events dispatched
    /// without a target
    /// </summary>
    /// <param name="target">The target to listen to</param>
    protected void ListenOnlyTo(object? target)
    {
      _processTarget = target;
      _filterByTarget = true;
    }

    /// <summary>
    /// Helper method is meant to handle the internal event processing and pass it along to the abstracted process
    /// method
    /// </summary>
    /// <param name="evt">The event that is being processed</param>
    public void Process(IEvent evt)
    {
      if (evt is Event<T> @event)
        Process(@event);
    }

    /// <summary>
    /// Helper method to determine if we should process this event listener
    /// </summary>
    /// <param name="evt">The event that is being processed</param>
    /// <returns>Will return a boolean determining if we should process the event listener</returns>
    public virtual bool ShouldProcess(IEvent evt)
    {
      if (evt is Event<T> @event)
        return ShouldProcess(@event);
      return false;
    }

    /// <summary>
    /// The event that we should be processing when it is triggered
    /// </summary>
    /// <param name="evt">The current event object that was triggered</param>
    public abstract void Process(IEvent<T> evt);

    /// <summary>
    /// Helper method to determine if we should process this event listener
    /// </summary>
    /// <param name="evt">The event that is being processed</param>
    /// <returns>Will return a boolean determining if we should process the event listener</returns>
    public virtual bool ShouldProcess(IEvent<T> evt)
    {
      return !_filterByTarget || ReferenceEquals(_processTarget, evt.Target);
    }
  }
}
