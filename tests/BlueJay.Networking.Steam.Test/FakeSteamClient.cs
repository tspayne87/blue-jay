using BlueJay.Networking.Steam.Internal;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Stands in for the Steam client. Callbacks added to <see cref="Waiting"/> are raised by the next RunCallbacks, like Steam does
/// </summary>
internal sealed class FakeSteamClient : ISteamClientApi
{
  public readonly Queue<Action<FakeSteamClient>> Waiting = new();
  public Action? BeforeCallbacks;
  public Exception? StartError;
  public Exception? UserError;
  public bool Restart;
  public int Restarts, Starts, Runs, Stops;

  public bool IsRunning { get; set; }
  public ulong UserId { get => UserError != null ? throw UserError : _userId; init => _userId = value; }
  private readonly ulong _userId = 76561190000000001ul;
  public string UserName { get; set; } = "Jay";
  public string Language => "english";
  public bool IsConnected { get; set; } = true;

  public event Action<bool>? OverlayChanged;
  public event Action<bool>? ConnectionChanged;
  public event Action? SteamClosed;
  public event Action<Exception>? CallbackFailed;
  public event Action<object>? EventReceived;
  public event Action<ulong>? LobbyRequested;

  public bool HasSubscribers => OverlayChanged != null || ConnectionChanged != null || SteamClosed != null || CallbackFailed != null
    || EventReceived != null || LobbyRequested != null;

  public void RaiseOverlay(bool active) => OverlayChanged?.Invoke(active);
  public void RaiseConnection(bool connected) => ConnectionChanged?.Invoke(connected);
  public void RaiseFailure(Exception exception) => CallbackFailed?.Invoke(exception);
  public void RaiseEvent(object evt) => EventReceived?.Invoke(evt);
  public void RaiseLobby(ulong lobby) => LobbyRequested?.Invoke(lobby);
  public void RaiseClosed()
  {
    IsRunning = false;
    SteamClosed?.Invoke();
  }

  public bool RestartIfNecessary(uint appId)
  {
    ++Restarts;
    return Restart;
  }

  public void Start(uint appId)
  {
    ++Starts;
    if (StartError != null)
      throw StartError;
    IsRunning = true;
  }

  public void RunCallbacks()
  {
    ++Runs;
    BeforeCallbacks?.Invoke();
    while (Waiting.TryDequeue(out var callback))
      callback(this);
  }

  public void Stop()
  {
    ++Stops;
    IsRunning = false;
  }
}
