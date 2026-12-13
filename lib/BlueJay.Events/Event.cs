using BlueJay.Events.Interfaces;

namespace BlueJay.Events
{
  /// <summary>
  /// The event object that will be sent when an event is triggered
  /// </summary>
  /// <typeparam name="T">The data that is sent from the triggered event</typeparam>
  internal class Event<T> : IEvent<T>, IInternalEvent, IDisposable
  {
    /// <summary>
    /// The data that comes along with the event
    /// </summary>
    public T Data { get; private set; }

    /// <summary>
    /// The current name of the event
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// If this event is concidered complete and should stop processing
    /// </summary>
    public bool IsComplete { get; private set; }

    /// <summary>
    /// The current target we are working with
    /// </summary>
    public object? Target { get; private set; }

    /// <summary>
    /// Timeout down till the event should be triggered
    /// </summary>
    public float Timeout { get; set; }

    /// <summary>
    /// If this event is currently cancelled and should be removed from the queue and not processed
    /// </summary>
    public bool IsCancelled { get; set; }

    /// <inheritdoc />
    public Type DataType => typeof(T);

    /// <summary>
    /// Constructor method to build out the event object with a easy way of doing it
    /// </summary>
    /// <param name="data">The data we are working with this event</param>
    /// <param name="target">The current target this event was triggered on</param>
    /// <param name="timeout">Milliseconds to wait before the event is processed</param>
    public Event(T data, object? target = null, int timeout = 0)
    {
      Data = data;
      Name = data != null ? data.GetType().Name : string.Empty;
      Target = target;
      IsComplete = false;
      Timeout = timeout;
      IsCancelled = false;
    }

    /// <summary>
    /// Method is meant to stop the event cycle from moving forward and make sure that no other event listeners past the
    /// one that called this method gets ran
    /// </summary>
    public void StopPropagation()
    {
      IsComplete = true;
    }

    /// <summary>
    /// Cancels the event so it is not processed, returned from dispatch so cancelling does not need another object
    /// </summary>
    public void Dispose() => IsCancelled = true;

    /// <summary>
    /// Points a reused event at new data, used by immediate dispatches that keep a few events to hand out again
    /// </summary>
    /// <param name="data">The event data</param>
    /// <param name="target">The target of the event</param>
    internal void Set(T data, object? target)
    {
      Data = data;
      Name = data != null ? data.GetType().Name : string.Empty;
      Target = target;
      Reset();
    }

    /// <summary>
    /// Resets the event so the queue can send the same instance again, used for the lifecycle events
    /// </summary>
    internal void Reset()
    {
      IsComplete = false;
      IsCancelled = false;
      Timeout = 0;
    }
  }
}
