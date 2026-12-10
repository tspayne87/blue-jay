using BlueJay.Core.Interfaces;
using BlueJay.Events.Interfaces;
using BlueJay.Events.Lifecycle;
using System.Collections.Concurrent;
using System.Reflection;

namespace BlueJay.Events
{
  /// <summary>
  /// The event queue is meant to handle the current queue and reset to handle the next defered queue
  /// </summary>
  /// <remarks>
  /// The queue is not thread safe, dispatch events and add listeners from the game thread only.
  /// Listeners are looked up by the runtime type of the event data, so an event dispatched through a base type or
  /// <see cref="object"/> reaches the listeners for its actual type. Listener lists are copied when they change, so
  /// listeners can add or remove listeners while an event is being processed without skipping anyone.
  /// An immediate event dispatched when no listener exists for its type is skipped. A delayed event is always queued
  /// and goes to whichever listeners exist when its delay ends.
  /// </remarks>
  internal class EventQueue : IEventQueue
  {
    /// <summary>
    /// Creates events for data whose runtime type differs from the type it was dispatched as, one compiled per type
    /// </summary>
    private static readonly ConcurrentDictionary<Type, Func<object, object?, int, IEvent>> _eventFactories = new();

    /// <summary>
    /// The generic factory method used to build the per type event factories
    /// </summary>
    private static readonly MethodInfo _createEventMethod = typeof(EventQueue)
      .GetMethod(nameof(CreateEvent), BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>
    /// Returned when nothing was queued so dispatching to no listeners does not allocate
    /// </summary>
    private static readonly IDisposable _noopUnsubscriber = new EventUnsubscriber(null);

    /// <summary>
    /// Incremented for each listener added so listeners with the same weight keep their insertion order
    /// </summary>
    private long _sequence;
    /// <summary>
    /// The delta service that will handle the countdown
    /// </summary>
    private readonly IDeltaService _delta;

    /// <summary>
    /// The current null weight which allows for 100000 events to be added without a weight attached
    /// </summary>
    private int _nullWeight = int.MaxValue - 100000;

    /// <summary>
    /// The current queue we are working with on any particular frame
    /// </summary>
    private readonly Queue<IEvent?> _current = new Queue<IEvent?>();

    /// <summary>
    /// The next queue that should store the defered events that should be handled in the next frame
    /// </summary>
    private readonly Queue<IEvent?> _next = new Queue<IEvent?>();

    /// <summary>
    /// All the handlers we are dealing with when processing events
    /// </summary>
    private readonly Dictionary<Type, EventListenerWeight[]> _handlers = new Dictionary<Type, EventListenerWeight[]>();

    /// <summary>
    /// Constructor meant to inject various services for use inside the class
    /// </summary>
    /// <param name="delta">The delta service that will handle the countdown</param>
    public EventQueue(IDeltaService delta)
    {
      _delta = delta;
    }

    /// <inheritdoc />
    public void DispatchEvent<T>(T evt, object? target = null)
    {
      DispatchDelayedEvent(evt, 0, target);
    }

    /// <inheritdoc />
    public void DispatchEventOnce<T>(T evt)
    {
      if (evt == null)
        return;

      var type = evt.GetType();
      if (!IsPending(_current, type) && !IsPending(_next, type))
        DispatchDelayedEvent(evt, 0, null);
    }

    /// <inheritdoc />
    public IDisposable DispatchDelayedEvent<T>(T evt, int timeout, object? target = null)
    {
      if (evt == null)
        return _noopUnsubscriber;

      var type = evt.GetType();

      // Immediate events with no listener are skipped so they cost nothing. Delayed events are always queued and
      // matched to listeners when they fire, so a listener added during the delay still receives them.
      if (timeout <= 0 && (!_handlers.TryGetValue(type, out var handlers) || handlers.Length == 0))
        return _noopUnsubscriber;

      // Build the event around the runtime type so the listeners registered for that type can read it
      var @event = type == typeof(T)
        ? new Event<T>(evt, target, timeout)
        : _eventFactories.GetOrAdd(type, BuildEventFactory)(evt, target, timeout);

      _next.Enqueue(@event);
      return new EventUnsubscriber((IInternalEvent)@event);
    }

    /// <inheritdoc />
    public IDisposable Timeout(Action callback, int timeout = -1)
    {
      IDisposable? listener = null;

      listener = AddEventListener<TimeoutEvent>((x, obj) =>
      {
        if (obj is IDisposable targetListener && listener == targetListener)
        {
          callback();
          targetListener.Dispose();
        }
        return true;
      });

      return new ZipDisposable(listener, DispatchDelayedEvent(new TimeoutEvent(), timeout, listener));
    }

    /// <inheritdoc />
    public IDisposable AddEventListener<T>(IEventListener<T> handler, int? weight = null)
    {
      var type = typeof(T);
      var entry = new EventListenerWeight(handler, weight ?? _nullWeight++, _sequence++);

      // Copy on write, a dispatch already walking the old array is not affected
      _handlers.TryGetValue(type, out var current);
      current ??= [];
      var index = current.Length;
      while (index > 0 && entry.RunsBefore(current[index - 1]))
        --index;

      var updated = new EventListenerWeight[current.Length + 1];
      Array.Copy(current, 0, updated, 0, index);
      updated[index] = entry;
      Array.Copy(current, index, updated, index + 1, current.Length - index);
      _handlers[type] = updated;

      return new Unsubscriber(_handlers, entry, type);
    }

    /// <inheritdoc />
    public IDisposable AddEventListener<T>(Func<T, bool> callback, int? weight = null)
    {
      return AddEventListener(new CallbackListener<T>((x, t) => callback(x), null, false), weight);
    }

    /// <inheritdoc />
    public IDisposable AddEventListener<T>(Func<T, object?, bool> callback, int? weight = null)
    {
      return AddEventListener(new CallbackListener<T>(callback, null, false), weight);
    }

    /// <inheritdoc />
    public IDisposable AddEventListener<T>(Func<T, bool> callback, object? target, int? weight = null)
    {
      return AddEventListener(new CallbackListener<T>((x, t) => callback(x), target, true), weight);
    }

    /// <inheritdoc />
    public IDisposable AddEventListener<T>(Func<T, object?, bool> callback, object? target, int? weight = null)
    {
      return AddEventListener(new CallbackListener<T>(callback, target, true), weight);
    }

    /// <inheritdoc />
    public void Update()
    {
      while (_current.Count > 0)
      {
        ProcessEvent(_current.Dequeue());
      }
    }

    /// <inheritdoc />
    public void Draw()
    {
      ProcessEvent(new Event<DrawEvent>(new DrawEvent()));
    }

    /// <inheritdoc />
    public void Activate()
    {
      ProcessEvent(new Event<ActivateEvent>(new ActivateEvent()));
    }

    /// <inheritdoc />
    public void Deactivate()
    {
      ProcessEvent(new Event<DeactivateEvent>(new DeactivateEvent()));
    }

    /// <inheritdoc />
    public void Exit()
    {
      ProcessEvent(new Event<ExitEvent>(new ExitEvent()));
      Tick(true);
      Update();
    }

    /// <inheritdoc />
    public void Tick(bool excludeUpdate = false)
    {
      if (!excludeUpdate)
        DispatchEvent(new UpdateEvent());
      while (_next.Count > 0)
      {
        _current.Enqueue(_next.Dequeue());
      }
    }

    /// <summary>
    /// Process and event and pass that details to the handlers
    /// </summary>
    /// <typeparam name="T">The type of event we need to process</typeparam>
    /// <param name="evt">The event we need to process</param>
    private void ProcessEvent(IEvent? evt)
    {
      if (evt == null)
        return;

      if (evt is IInternalEvent iEvt && iEvt.IsCancelled)
        return;

      if (evt is IInternalEvent internalEvt && ShouldEventNotProcess(internalEvt))
      {
        _next.Enqueue(evt);
        return;
      }

      if (evt is IInternalEvent typedEvt && _handlers.TryGetValue(typedEvt.DataType, out var handlers))
      {
        // The array is never changed in place, listeners added or removed while processing make a new one
        foreach (var handler in handlers)
        {
          if (!handler.Removed && handler.EventListener.ShouldProcess(evt))
          {
            handler.EventListener.Process(evt);

            // Break out of the look so we do not process any more handlers since stop propagation was called
            if (evt.IsComplete)
            {
              break;
            }
          }
        }
      }
    }

    /// <summary>
    /// Helper method meant to handle if this event should be processed and update the timeout for the event itself
    /// </summary>
    /// <param name="evt">The event that should be processed</param>
    /// <returns>Will return true if we do not need to process the event</returns>
    private bool ShouldEventNotProcess(IInternalEvent evt)
    {
      evt.Timeout -= _delta.Delta;
      return evt.Timeout > 0;
    }

    /// <summary>
    /// Disposable class is meant to remove an event from the queue and not process it
    /// </summary>
    private class EventUnsubscriber : IDisposable
    {
      /// <summary>
      /// The event that needs to be cancelled
      /// </summary>
      private readonly IInternalEvent? _event;

      /// <summary>
      /// Constructor meant to create the disposable so that the event can be cancelled if needed
      /// </summary>
      /// <param name="event">The event that needs to be cancelled</param>
      public EventUnsubscriber(IInternalEvent? @event)
      {
        _event = @event;
      }

      /// <summary>
      /// Disposable that is meant to cancel the current event so it is not processed
      /// </summary>
      public void Dispose()
      {
        if (_event != null)
          _event.IsCancelled = true;
      }
    }

    /// <summary>
    /// Helper method to check if an event of a type is already waiting in a queue
    /// </summary>
    /// <param name="queue">The queue to look through</param>
    /// <param name="type">The event data type we are looking for</param>
    /// <returns>Will return true if a live event of that type is queued</returns>
    private static bool IsPending(Queue<IEvent?> queue, Type type)
    {
      foreach (var item in queue)
        if (item is IInternalEvent evt && !evt.IsCancelled && evt.DataType == type)
          return true;
      return false;
    }

    /// <summary>
    /// Builds a factory that creates an event for a specific runtime data type
    /// </summary>
    /// <param name="type">The runtime type of the event data</param>
    /// <returns>A factory that creates the typed event</returns>
    private static Func<object, object?, int, IEvent> BuildEventFactory(Type type)
      => _createEventMethod.MakeGenericMethod(type).CreateDelegate<Func<object, object?, int, IEvent>>();

    /// <summary>
    /// Creates a typed event from data that was dispatched as a less specific type
    /// </summary>
    private static IEvent CreateEvent<TData>(object data, object? target, int timeout)
      => new Event<TData>((TData)data, target, timeout);

    /// <summary>
    /// The disposable class that is meant remove a handle from all the handlers
    /// </summary>
    private class Unsubscriber : IDisposable
    {
      /// <summary>
      /// The handlers that exist in the system
      /// </summary>
      private readonly Dictionary<Type, EventListenerWeight[]> _handlers;

      /// <summary>
      /// The listener entry we will need to remove when the time comes
      /// </summary>
      private readonly EventListenerWeight _entry;

      /// <summary>
      /// The current handler key we are working with
      /// </summary>
      private readonly Type _key;

      /// <summary>
      /// Constructor meant to inject various pieces to find out where to remove certain things
      /// </summary>
      /// <param name="handlers">The handlers that exist in the system</param>
      /// <param name="entry">The listener entry to remove</param>
      /// <param name="key">The event type the listener was added for</param>
      internal Unsubscriber(Dictionary<Type, EventListenerWeight[]> handlers, EventListenerWeight entry, Type key)
      {
        _handlers = handlers;
        _entry = entry;
        _key = key;
      }

      /// <summary>
      /// Dispose of the handler so that it is no longer called, safe to call more than once and while processing
      /// </summary>
      public void Dispose()
      {
        if (_entry.Removed)
          return;
        _entry.Removed = true;

        if (!_handlers.TryGetValue(_key, out var current))
          return;

        var index = Array.IndexOf(current, _entry);
        if (index < 0)
          return;

        // Copy on write, a dispatch already walking the old array skips the entry through the removed flag
        var updated = new EventListenerWeight[current.Length - 1];
        Array.Copy(current, 0, updated, 0, index);
        Array.Copy(current, index + 1, updated, index, current.Length - index - 1);
        _handlers[_key] = updated;
      }
    }
  }
}
