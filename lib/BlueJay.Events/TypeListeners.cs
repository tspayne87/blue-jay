using System;
using System.Collections.Generic;

namespace BlueJay.Events
{
  /// <summary>
  /// The listeners of one event type. Listeners that only take events for one target are filed under that target, so a
  /// dispatch only asks the listeners that can take it: the shared ones and the ones filed under its target. Each list is
  /// sorted by weight and copied when it changes, so a dispatch walking one is never affected by listeners being added or
  /// removed, and keeping lists per target keeps those copies small
  /// </summary>
  internal sealed class TypeListeners
  {
    /// <summary>
    /// The empty list, shared so empty buckets do not allocate
    /// </summary>
    private static readonly EventListenerWeight[] _empty = [];

    /// <summary>
    /// Listeners filed under a target, by target. A bucket is dropped when its last listener goes, so removed elements
    /// are not kept alive by the queue
    /// </summary>
    private readonly Dictionary<object, EventListenerWeight[]> _byTarget = new Dictionary<object, EventListenerWeight[]>(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Listeners that are asked about every event of the type
    /// </summary>
    public EventListenerWeight[] Shared { get; private set; } = _empty;

    /// <summary>
    /// Listeners that only take events dispatched without a target
    /// </summary>
    public EventListenerWeight[] Untargeted { get; private set; } = _empty;

    /// <summary>
    /// The number of listeners of the type
    /// </summary>
    public int Count { get; private set; }

    /// <summary>
    /// The listeners filed under a target, besides the shared ones
    /// </summary>
    /// <param name="target">The target of the event, null when it has none</param>
    /// <returns>Will return the filed listeners in weight order</returns>
    public EventListenerWeight[] For(object? target)
    {
      if (target == null)
        return Untargeted;
      return _byTarget.TryGetValue(target, out var listeners) ? listeners : _empty;
    }

    /// <summary>
    /// Adds a listener to the list it is filed under
    /// </summary>
    /// <param name="entry">The listener to add</param>
    public void Add(EventListenerWeight entry)
    {
      if (!entry.Filed)
        Shared = Insert(Shared, entry);
      else if (entry.Target == null)
        Untargeted = Insert(Untargeted, entry);
      else
        _byTarget[entry.Target] = Insert(_byTarget.TryGetValue(entry.Target, out var current) ? current : _empty, entry);
      Count++;
    }

    /// <summary>
    /// Removes a listener from the list it is filed under
    /// </summary>
    /// <param name="entry">The listener to remove</param>
    public void Remove(EventListenerWeight entry)
    {
      if (!entry.Filed)
        Shared = Delete(Shared, entry);
      else if (entry.Target == null)
        Untargeted = Delete(Untargeted, entry);
      else if (_byTarget.TryGetValue(entry.Target, out var current))
      {
        var updated = Delete(current, entry);
        if (updated.Length == 0)
          _byTarget.Remove(entry.Target);
        else
          _byTarget[entry.Target] = updated;
      }
      Count--;
    }

    /// <summary>
    /// Makes a copy of the list with the listener added in weight order, after listeners of the same weight
    /// </summary>
    private static EventListenerWeight[] Insert(EventListenerWeight[] current, EventListenerWeight entry)
    {
      var index = current.Length;
      while (index > 0 && entry.RunsBefore(current[index - 1]))
        --index;

      var updated = new EventListenerWeight[current.Length + 1];
      Array.Copy(current, 0, updated, 0, index);
      updated[index] = entry;
      Array.Copy(current, index, updated, index + 1, current.Length - index);
      return updated;
    }

    /// <summary>
    /// Makes a copy of the list without the listener
    /// </summary>
    private static EventListenerWeight[] Delete(EventListenerWeight[] current, EventListenerWeight entry)
    {
      var index = Array.IndexOf(current, entry);
      if (index < 0)
        return current;
      if (current.Length == 1)
        return _empty;

      var updated = new EventListenerWeight[current.Length - 1];
      Array.Copy(current, 0, updated, 0, index);
      Array.Copy(current, index + 1, updated, index, current.Length - index - 1);
      return updated;
    }
  }
}
