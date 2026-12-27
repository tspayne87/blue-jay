using BlueJay.Networking.Steam.Events;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Tests for how requests to Steam end
/// </summary>
public class SteamRequestsTests : IDisposable
{
  private readonly SteamGame _game = new SteamGame();
  private readonly FirstView _view;
  private readonly TaskCompletionSource<string> _answer = new TaskCompletionSource<string>();

  public SteamRequestsTests() => _view = _game.Root.SetStartView<FirstView>();

  public void Dispose() => _game.Dispose();

  /// <summary>
  /// Makes a request that sends its answer, or "failed", as an event of the view
  /// </summary>
  private bool Request(Func<Task<string>>? request = null)
    => _view.Requests.Run(request ?? (() => _answer.Task), _view.Send, () => _view.Send("failed"));

  /// <summary>
  /// Runs an action on a thread of its own and waits for it
  /// </summary>
  private static int OnAnotherThread(Action action)
  {
    var id = 0;
    var thread = new Thread(() =>
    {
      id = Environment.CurrentManagedThreadId;
      action();
    });
    thread.Start();
    thread.Join();
    return id;
  }

  [Fact]
  public void AnswersFromAnotherThreadArriveOnTheGameThread()
  {
    var completedOn = 0;
    Assert.True(_view.Requests.Run(() => _answer.Task, x =>
    {
      completedOn = Environment.CurrentManagedThreadId;
      _view.Send(x);
    }, () => { }));

    var other = OnAnotherThread(() => _answer.SetResult("done"));
    Assert.Equal(0, completedOn); // Waits for the frame

    _game.Frames();
    Assert.NotEqual(other, completedOn);
    Assert.Equal(Environment.CurrentManagedThreadId, completedOn);
    Assert.Equal(Environment.CurrentManagedThreadId, _view.EventThread);
    Assert.Equal("done", Assert.Single(_view.Events));
  }

  [Fact]
  public void FinishedRequestStillWaitsForTheFrame()
  {
    var completed = false;
    _view.Requests.Run(() => Task.FromResult(1), _ => completed = true, () => { });

    Assert.False(completed);
    _game.Frames(1);
    Assert.True(completed);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void ErrorsFailTheRequest(bool beforeTheTask)
  {
    var error = new Exception("broken");
    Request(() => beforeTheTask ? throw error : Task.FromException<string>(error));
    _game.Frames();

    Assert.Collection(_view.Events,
      x => Assert.Same(error, Assert.IsType<SteamErrorEvent>(x).Exception),
      x => Assert.Equal("failed", x));
  }

  [Fact]
  public void AnswersGoToTheViewThatAsked()
  {
    Request();
    var second = _game.Root.SetStartView<SecondView>();
    _answer.SetResult("done");
    _game.Frames();
    Assert.Empty(second.Events);
    Assert.Empty(_view.Events);

    _game.Root.SetStartView<FirstView>();
    _game.Frames(1);
    Assert.Equal("done", Assert.Single(_view.Events));
  }

  [Fact]
  public void DisposedViewsGetNoAnswer()
  {
    var ended = false;
    _view.Requests.Run(() => _answer.Task, _ => ended = true, () => ended = true);
    _game.Root.SetStartView<SecondView>();
    _view.Dispose();

    _answer.SetResult("done");
    _game.Frames();
    _game.Session.Dispose();
    Assert.False(ended);
  }

  [Fact]
  public void ClosingSteamFailsWaitingRequestsOnce()
  {
    Request();
    _game.Client.Waiting.Enqueue(x => x.RaiseClosed());
    _game.Frames();
    _answer.SetException(new Exception("too late"));
    _game.Frames();

    Assert.Equal("failed", Assert.Single(_view.Events.OfType<string>()));
    Assert.Empty(_view.Events.OfType<SteamErrorEvent>());
  }

  [Fact]
  public void NothingIsRequestedWithoutSteam()
  {
    _game.Session.Dispose();
    var asked = false;

    Assert.False(Request(() =>
    {
      asked = true;
      return _answer.Task;
    }));
    _game.Frames();
    Assert.False(asked);
    Assert.Empty(_view.Events);
  }
}
