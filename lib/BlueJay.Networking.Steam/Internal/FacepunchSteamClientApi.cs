using BlueJay.Networking.Steam.Events;
using Steamworks;
using Steamworks.Data;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// The Steam client through Facepunch.Steamworks
/// </summary>
internal sealed class FacepunchSteamClientApi : ISteamClientApi
{
  /// <inheritdoc />
  public event Action<bool>? OverlayChanged;

  /// <inheritdoc />
  public event Action<bool>? ConnectionChanged;

  /// <inheritdoc />
  public event Action? SteamClosed;

  /// <inheritdoc />
  public event Action<Exception>? CallbackFailed;

  /// <inheritdoc />
  public event Action<object>? EventReceived;

  /// <inheritdoc />
  public event Action<ulong>? LobbyRequested;

  /// <inheritdoc />
  public bool IsRunning => SteamClient.IsValid;

  /// <inheritdoc />
  public ulong UserId => SteamClient.SteamId;

  /// <inheritdoc />
  public string UserName => SteamClient.Name;

  /// <inheritdoc />
  public string Language => SteamApps.GameLanguage;

  /// <inheritdoc />
  public bool IsConnected => SteamClient.IsLoggedOn;

  /// <inheritdoc />
  public bool RestartIfNecessary(uint appId) => SteamClient.RestartAppIfNecessary(appId);

  /// <inheritdoc />
  public void Start(uint appId)
  {
    // The default runs callbacks on a background loop, and the event queue may only be used from the game thread
    SteamClient.Init(appId, asyncCallbacks: false);

    SteamFriends.OnGameOverlayActivated += OnOverlay;
    SteamUser.OnSteamServersConnected += OnConnected;
    SteamUser.OnSteamServersDisconnected += OnDisconnected;
    SteamUser.OnSteamServerConnectFailure += OnDisconnected;
    SteamUtils.OnSteamShutdown += OnShutdown;
    Dispatch.OnException += OnException;
    SteamUserStats.OnUserStatsStored += OnStatsStored;
    SteamUserStats.OnAchievementProgress += OnAchievementStored;
    SteamFriends.OnPersonaStateChange += OnFriendChanged;
    SteamFriends.OnGameRichPresenceJoinRequested += OnJoinRequested;
    SteamFriends.OnGameLobbyJoinRequested += OnLobbyRequested;
  }

  /// <inheritdoc />
  public void RunCallbacks() => SteamClient.RunCallbacks();

  /// <inheritdoc />
  public void Stop()
  {
    Unsubscribe();
    SteamClient.Shutdown();
  }

  /// <summary>
  /// Facepunch's events are static and outlive the connection, so they have to be let go of
  /// </summary>
  private void Unsubscribe()
  {
    SteamFriends.OnGameOverlayActivated -= OnOverlay;
    SteamUser.OnSteamServersConnected -= OnConnected;
    SteamUser.OnSteamServersDisconnected -= OnDisconnected;
    SteamUser.OnSteamServerConnectFailure -= OnDisconnected;
    SteamUtils.OnSteamShutdown -= OnShutdown;
    Dispatch.OnException -= OnException;
    SteamUserStats.OnUserStatsStored -= OnStatsStored;
    SteamUserStats.OnAchievementProgress -= OnAchievementStored;
    SteamFriends.OnPersonaStateChange -= OnFriendChanged;
    SteamFriends.OnGameRichPresenceJoinRequested -= OnJoinRequested;
    SteamFriends.OnGameLobbyJoinRequested -= OnLobbyRequested;
  }

  private void OnOverlay(bool active) => OverlayChanged?.Invoke(active);

  private void OnConnected() => ConnectionChanged?.Invoke(true);

  private void OnDisconnected() => ConnectionChanged?.Invoke(false);

  private void OnException(Exception exception) => CallbackFailed?.Invoke(exception);

  private void OnStatsStored(Result result)
    => EventReceived?.Invoke(new SteamStatsStoredEvent(result == Result.OK ? null : result.ToString()));

  private void OnAchievementStored(Achievement achievement, int current, int max)
    => EventReceived?.Invoke(new SteamAchievementStoredEvent(achievement.Identifier, current, max));

  private void OnFriendChanged(Friend friend)
    => EventReceived?.Invoke(new SteamFriendChangedEvent(FacepunchSteamFriendsApi.Read(friend)));

  private void OnJoinRequested(Friend friend, string connect)
    => EventReceived?.Invoke(new SteamJoinRequestedEvent(new SteamUserId(friend.Id), connect));

  private void OnLobbyRequested(Lobby lobby, SteamId friend) => LobbyRequested?.Invoke(lobby.Id);

  private void OnShutdown()
  {
    Unsubscribe();
    SteamClosed?.Invoke();
  }
}
