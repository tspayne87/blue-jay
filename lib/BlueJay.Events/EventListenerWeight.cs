using BlueJay.Events.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace BlueJay.Events
{
  /// <summary>
  /// Private object meant to handle the different weights for listeners
  /// </summary>
  internal class EventListenerWeight
  {
    /// <summary>
    /// The event listener that should be used
    /// </summary>
    public IEventListener EventListener { get; private set; }

    /// <summary>
    /// The order event listeners will be handled in from lowest to highest
    /// </summary>
    public int Weight { get; private set; }

    /// <summary>
    /// The order this listener was added in, used to keep listeners with the same weight in insertion order
    /// </summary>
    public long Sequence { get; private set; }

    /// <summary>
    /// Set once the listener has been unsubscribed so a dispatch already in progress skips it
    /// </summary>
    public bool Removed { get; set; }

    /// <summary>
    /// If the listener is filed under <see cref="Target"/>, so only events for that target reach it
    /// </summary>
    public bool Filed { get; }

    /// <summary>
    /// The target the listener is filed under, null meaning events without a target
    /// </summary>
    public object? Target { get; }

    /// <summary>
    /// Constructor meant to be a builder for the object
    /// </summary>
    /// <param name="eventListener">The event listener that should be used</param>
    /// <param name="weight">The order event listeners will be handled in from lowest to highest</param>
    /// <param name="sequence">The order this listener was added in</param>
    public EventListenerWeight(IEventListener eventListener, int weight, long sequence)
    {
      EventListener = eventListener;
      Weight = weight;
      Sequence = sequence;
      Filed = eventListener.TryGetTarget(out var target);
      Target = target;
    }

    /// <summary>
    /// Determines if this listener should run before another one
    /// </summary>
    /// <param name="other">The listener to compare against</param>
    /// <returns>Will return true if this listener has a lower weight, or the same weight and was added first</returns>
    public bool RunsBefore(EventListenerWeight other)
      => Weight != other.Weight ? Weight < other.Weight : Sequence < other.Sequence;
  }
}
