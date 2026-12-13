# BlueJay Events
The event queue systems use to talk to each other without knowing about each other. Each view has its own queue through its DI scope.

## Dispatching
- `DispatchEvent(evt, target)` queues the event for the next frame, it is never processed in the frame it was sent.
- `DispatchEventOnce(evt)` does the same but keeps only one waiting event of that type, whether it is waiting for this frame or the next.
- `DispatchDelayedEvent(evt, timeout, target)` queues the event to run after the timeout in milliseconds. Delayed events are always queued so a listener added before they fire still receives them. Disposing the returned value cancels the event.
- `Timeout(callback, timeout)` runs a callback after the timeout. Timeouts are kept in their own list, a timeout added by another timeout's callback runs on a later frame.
- `HasListeners<T>()` tells callers whether anyone listens, so they can skip building events nobody will receive. The entity addon events and the input systems use it.

## Listening
- Listeners are found by the runtime type of the event data, so `DispatchEvent<Base>(derived)` reaches the listeners for the derived type, not `Base`.
- Listeners run from the lowest weight to the highest, listeners with the same weight run in the order they were added.
- A listener with no target receives every event of its type. A listener with a target only receives events sent to that target. Passing `null` as the target explicitly means only events sent without a target.
- Returning false from a callback, or calling `StopPropagation`, stops later listeners from receiving the event.
- Listeners can be added or removed while an event is being processed. A removed listener stops at once, an added listener first receives the next event.
- **Targeted listeners are filed by target.** A listener limited to one target (the target overloads of `AddEventListener`, or an `EventListener` that sets `ProcessTarget` in its constructor) is filed under that target when it is added. A dispatch only asks the shared listeners and the ones filed under its target, merged in weight order, so sending to one of many elements costs the same as sending to one. Adding or removing an element's listener only copies that element's list, and the list is dropped with its last listener, so the queue does not keep removed elements alive.
  - A listener that overrides `ShouldProcess` decides for itself and is not filed: it is asked about every event of its type.
  - `ProcessTarget` is read when the listener is added. Changing it afterwards does not move the listener.
- **Immediate events are reused.** `DispatchEventNow` takes its event object from a small pool and puts it back when the dispatch returns, so it does not allocate. A listener must not keep the `IEvent` it was given; copy what it needs from it. Queued and delayed events are not pooled.

## Frame loop
`IEventProcessor` drives the queue once per frame: `Update` moves next frame's events into the current queue, runs timeouts and processes the events, then `Draw` sends the draw event. These loop methods live on an internal interface so game code can only dispatch and listen. The update and draw events are reused every frame, so a frame with no other events does not allocate.

## Rules
- The queue is not thread safe, use it from the main thread only.
