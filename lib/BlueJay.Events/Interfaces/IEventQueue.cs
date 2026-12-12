using System;

namespace BlueJay.Events.Interfaces
{
  /// <summary>
  /// The queue that systems dispatch events through and listen to events on
  /// </summary>
  public interface IEventQueue
  {
    /// <summary>
    /// Helper method is meant to dispatch events, this will defer them to the next frame for the event queue and will not be processed
    /// in the same frame it is triggered
    /// </summary>
    /// <typeparam name="T">The type of event we are working with</typeparam>
    /// <param name="evt">The event that is being triggered</param>
    /// <param name="target">The target this event is being triggered on</param>
    void DispatchEvent<T>(T evt, object? target = null);

    /// <summary>
    /// Processes an event right away instead of deferring it to the next frame, every listener for it runs before this returns
    /// </summary>
    /// <remarks>
    /// Meant for code that needs to know what the listeners did, such as UI events bubbling from an element to its parents.
    /// Listeners can call this too: the listener lists are snapshots, so adding or removing listeners while it runs is safe.
    /// </remarks>
    /// <typeparam name="T">The type of event we are working with</typeparam>
    /// <param name="evt">The event that is being triggered</param>
    /// <param name="target">The target this event is being triggered on</param>
    /// <returns>Will return false if a listener stopped propagation, true otherwise (including when nothing listened)</returns>
    bool DispatchEventNow<T>(T evt, object? target = null);

    /// <summary>
    /// Helper method is meant to dispatch events, this will defer them to the next frame for the event queue and will not be processed
    /// in the same frame it is triggered.  However it will only keep one instance of the dispatched event
    /// </summary>
    /// <typeparam name="T">The type of event we are working with</typeparam>
    /// <param name="evt">The event that is being triggered</param>
    void DispatchEventOnce<T>(T evt);

    /// <summary>
    /// Determines if anything is listening for an event type, use it to skip building events nobody will receive
    /// </summary>
    /// <typeparam name="T">The event type</typeparam>
    /// <returns>Will return true if at least one listener is registered for exactly this type</returns>
    bool HasListeners<T>();

    /// <summary>
    /// Helper method is meant to dispatched events, this will defer them till the timeout from the arguments
    /// </summary>
    /// <remarks>
    /// A delayed event is queued even when nothing listens for it yet, and goes to the listeners that exist when the
    /// delay ends. An event with no delay is skipped if nothing listens for it when it is dispatched.
    /// </remarks>
    /// <typeparam name="T">The type of event we are working with</typeparam>
    /// <param name="evt">The event that is being triggered</param>
    /// <param name="timeout">The timeout that should be used when delaying the event</param>
    /// <param name="target">The target this event is being triggered on</param>
    IDisposable DispatchDelayedEvent<T>(T evt, int timeout, object? target = null);

    /// <summary>
    /// Helper method is meant to trigger a callback after the timeout clears
    /// </summary>
    /// <param name="callback">The function that will get called when</param>
    /// <param name="timeout">The current timeout that this callback should wait till it needs to be triggered</param>
    /// <returns>Will return the disposable to remove the timeout from being called</returns>
    IDisposable Timeout(Action callback, int timeout = -1);

    /// <summary>
    /// Helper method is meant to add on event listeners into the system so they can interact with events that get dispatched
    /// </summary>
    /// <typeparam name="T">The type of event we are working with</typeparam>
    /// <param name="handler">The handler when the event is fired</param>
    /// <param name="weight">The order event listeners will be handled in from lowest to highest</param>
    IDisposable AddEventListener<T>(IEventListener<T> handler, int? weight = null);

    /// <summary>
    /// Helper method is meant to add basic event listeners based on a callback into the system so they can interact
    /// with events that get dispatched
    /// </summary>
    /// <typeparam name="T">The type of event we are working with</typeparam>
    /// <param name="callback">The callback that should be called when the event listener is processed</param>
    /// <param name="weight">The weight of the listener, lower weights run first</param>
    IDisposable AddEventListener<T>(Func<T, bool> callback, int? weight = null);

    /// <summary>
    /// Helper method is meant to add basic event listeners based on a callback into the system so they can interact
    /// with events that get dispatched
    /// </summary>
    /// <typeparam name="T">The type of event we are working with</typeparam>
    /// <param name="callback">The callback that should be called when the event listener is processed</param>
    /// <param name="weight">The weight of the listener, lower weights run first</param>
    IDisposable AddEventListener<T>(Func<T, object?, bool> callback, int? weight = null);

    /// <summary>
    /// Helper method is meant to add basic event listeners based on a callback into the system so they can interact
    /// with events that get dispatched
    /// </summary>
    /// <typeparam name="T">The type of event we are working with</typeparam>
    /// <param name="callback">The callback that should be called when the event listener is processed</param>
    /// <param name="target">The target this callback should be attached to</param>
    /// <param name="weight">The weight of the listener, lower weights run first</param>
    IDisposable AddEventListener<T>(Func<T, bool> callback, object? target, int? weight = null);

    /// <summary>
    /// Helper method is meant to add basic event listeners based on a callback into the system so they can interact
    /// with events that get dispatched
    /// </summary>
    /// <typeparam name="T">The type of event we are working with</typeparam>
    /// <param name="callback">The callback that should be called when the event listener is processed</param>
    /// <param name="target">The target this callback should be attached to</param>
    /// <param name="weight">The weight of the listener, lower weights run first</param>
    IDisposable AddEventListener<T>(Func<T, object?, bool> callback, object? target, int? weight = null);
  }
}
