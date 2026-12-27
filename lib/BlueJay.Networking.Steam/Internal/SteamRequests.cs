using BlueJay.Events.Interfaces;
using BlueJay.Networking.Steam.Events;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// Makes requests to Steam for one view and brings the answers back to the game thread
/// </summary>
/// <remarks>
/// Facepunch's requests are tasks, and many of them finish on another thread. A request ends exactly once: with its result,
/// or as failed when it threw or Steam closed before answering. When the view is disposed its requests are dropped.
/// </remarks>
internal sealed class SteamRequests : IDisposable
{
  /// <summary>
  /// The connection to Steam
  /// </summary>
  private readonly SteamSession _session;

  /// <summary>
  /// The event queue of the view making the requests
  /// </summary>
  private readonly IEventQueue _queue;

  /// <summary>
  /// How to fail each request still waiting for an answer, only used on the game thread
  /// </summary>
  private readonly Dictionary<object, Action> _waiting = new Dictionary<object, Action>();

  /// <summary>
  /// Constructor to inject the session and the queue errors go to
  /// </summary>
  /// <param name="session">The connection to Steam</param>
  /// <param name="queue">The event queue of the view</param>
  public SteamRequests(SteamSession session, IEventQueue queue)
  {
    _session = session;
    _queue = queue;
    _session.Closed += FailAll;
  }

  /// <summary>
  /// Makes a request
  /// </summary>
  /// <typeparam name="T">What the request results in</typeparam>
  /// <param name="request">Starts the request</param>
  /// <param name="completed">Called on the game thread with the result</param>
  /// <param name="failed">Called on the game thread when there is no result</param>
  /// <returns>Will return false, calling nothing, if Steam is not available</returns>
  public bool Run<T>(Func<Task<T>> request, Action<T> completed, Action failed)
  {
    if (!_session.IsReady)
      return false;

    var key = new object();
    _waiting.Add(key, failed);

    Task<T> task;
    try
    {
      task = request();
    }
    catch (Exception e)
    {
      task = Task.FromException<T>(e);
    }

    // Always through the session, even when already done, so callers never get an answer before this returns
    task.ContinueWith(
      done => _session.Post(() => Finish(key, done, completed, failed)),
      CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    return true;
  }

  /// <summary>
  /// Passes on how a request ended, unless it was already failed or dropped
  /// </summary>
  private void Finish<T>(object key, Task<T> done, Action<T> completed, Action failed)
  {
    // Read before anything else so the exception always counts as handled
    var exception = done.Exception;
    if (!_waiting.Remove(key))
      return;

    if (done.IsCompletedSuccessfully)
    {
      completed(done.Result);
      return;
    }

    if (exception != null)
      _queue.DispatchEvent(new SteamErrorEvent(exception.GetBaseException()));
    failed();
  }

  /// <summary>
  /// Fails every waiting request, Steam closed and will not answer them
  /// </summary>
  private void FailAll()
  {
    var waiting = _waiting.Values.ToArray();
    _waiting.Clear();
    foreach (var failed in waiting)
      failed();
  }

  /// <summary>
  /// Drops every waiting request
  /// </summary>
  public void Dispose()
  {
    _session.Closed -= FailAll;
    _waiting.Clear();
  }
}
