using System.Diagnostics.CodeAnalysis;

namespace BlueJay.Networking.Internal;

/// <summary>
/// The events that wait to be dispatched, in order
/// </summary>
internal sealed class NetworkEvents
{
  /// <summary>
  /// The events, with the session they belong to or null when they stay even if it is left
  /// </summary>
  private readonly Queue<(object Event, NetworkSession? Session)> _events = new();

  /// <summary>
  /// Adds an event
  /// </summary>
  /// <param name="evt">The event</param>
  /// <param name="session">The session it belongs to, null when it stays even if that is left</param>
  public void Add(object evt, NetworkSession? session = null) => _events.Enqueue((evt, session));

  /// <summary>
  /// Takes the oldest event
  /// </summary>
  public bool TryDequeue([MaybeNullWhen(false)] out object evt)
  {
    var found = _events.TryDequeue(out var waiting);
    evt = waiting.Event;
    return found;
  }

  /// <summary>
  /// Drops the events of a session
  /// </summary>
  public void Forget(NetworkSession session)
  {
    for (var count = _events.Count; count > 0; --count)
      if (_events.Dequeue() is var waiting && waiting.Session != session)
        _events.Enqueue(waiting);
  }

  /// <summary>
  /// Drops everything
  /// </summary>
  public void Clear() => _events.Clear();
}
