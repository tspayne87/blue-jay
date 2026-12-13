using BlueJay.Events.Interfaces;
using System;
using System.Collections.Concurrent;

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
    /// Listener types that override a ShouldProcess method, by type. Their target check may not be the whole story, so
    /// the queue gives them every event
    /// </summary>
    private static readonly ConcurrentDictionary<Type, bool> _overridesShouldProcess = new ConcurrentDictionary<Type, bool>();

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
    /// <remarks>
    /// Set it before the listener is added: the queue files a listener under its target when it is added, so events for
    /// other targets never reach it. Listeners that override <c>ShouldProcess</c> are not filed and see every event.
    /// </remarks>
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

    /// <inheritdoc />
    bool IEventListener.TryGetTarget(out object? target)
    {
      target = _processTarget;
      return _filterByTarget && !_overridesShouldProcess.GetOrAdd(GetType(), OverridesShouldProcess);
    }

    /// <summary>
    /// Finds out if a listener type overrides either ShouldProcess method
    /// </summary>
    private static bool OverridesShouldProcess(Type type)
    {
      var typed = type.GetMethod(nameof(ShouldProcess), new[] { typeof(IEvent<T>) });
      var untyped = type.GetMethod(nameof(ShouldProcess), new[] { typeof(IEvent) });
      return typed?.DeclaringType != typeof(EventListener<T>) || untyped?.DeclaringType != typeof(EventListener<T>);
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
