using Steamworks;
using Steamworks.Data;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// Steam's lobbies through Facepunch.Steamworks
/// </summary>
internal sealed class FacepunchSteamLobbyApi : ISteamLobbyApi
{
  /// <summary>
  /// The lobby data that says which game it is for
  /// </summary>
  private const string GameKey = "bluejay";

  /// <summary>
  /// The lobby data with the name of the session
  /// </summary>
  private const string NameKey = "name";

  /// <summary>
  /// The data of a member who hosts
  /// </summary>
  private const string HostKey = "host";

  /// <inheritdoc />
  public string LaunchArguments => $"{string.Join(' ', Environment.GetCommandLineArgs().Skip(1))} {SteamApps.CommandLine}";

  /// <inheritdoc />
  public async Task<ulong> CreateAsync(int maxMembers)
    => await SteamMatchmaking.CreateLobbyAsync(maxMembers).ConfigureAwait(false) is { } lobby ? lobby.Id.Value : 0;

  /// <inheritdoc />
  public async Task<SessionReason?> JoinAsync(ulong lobby)
    => await new Lobby(lobby).Join().ConfigureAwait(false) switch
    {
      RoomEnter.Success => null,
      RoomEnter.DoesntExist => SessionReason.NotFound,
      RoomEnter.Full => SessionReason.Full,
      RoomEnter.Error => SessionReason.Error,
      RoomEnter.RatelimitExceeded => SessionReason.Unavailable,
      _ => SessionReason.NotAllowed
    };

  /// <inheritdoc />
  public void Leave(ulong lobby) => new Lobby(lobby).Leave();

  /// <inheritdoc />
  public ulong GetOwner(ulong lobby) => new Lobby(lobby).Owner.Id;

  /// <inheritdoc />
  public void SetOwner(ulong lobby, ulong user)
  {
    var steam = new Lobby(lobby);
    steam.Owner = new Friend(user);
  }

  /// <inheritdoc />
  public SteamLobbyMember[] GetMembers(ulong lobby)
  {
    var steam = new Lobby(lobby);
    return steam.Members.Select(x => new SteamLobbyMember(x.Id, int.TryParse(steam.GetMemberData(x, HostKey), out var turn) ? turn : 0)).ToArray();
  }

  /// <inheritdoc />
  public void SetHostTurn(ulong lobby, int turn) => new Lobby(lobby).SetMemberData(HostKey, turn.ToString());

  /// <inheritdoc />
  public void Describe(ulong lobby, string game, string name)
  {
    new Lobby(lobby).SetData(GameKey, game);
    new Lobby(lobby).SetData(NameKey, name);
  }

  /// <inheritdoc />
  public void SetVisibility(ulong lobby, SessionVisibility visibility)
  {
    var steam = new Lobby(lobby);
    if (visibility == SessionVisibility.Public)
      steam.SetPublic();
    else if (visibility == SessionVisibility.Friends)
      steam.SetFriendsOnly();
    else
      steam.SetPrivate();
  }

  /// <inheritdoc />
  public void SetJoinable(ulong lobby, bool joinable) => new Lobby(lobby).SetJoinable(joinable);

  /// <inheritdoc />
  public void OpenInvite(ulong lobby) => SteamFriends.OpenGameInviteOverlay(lobby);

  /// <inheritdoc />
  public async Task<SteamFoundLobby[]> SearchAsync(string game)
  {
    var found = await SteamMatchmaking.LobbyList.FilterDistanceWorldwide().WithSlotsAvailable(1).WithKeyValue(GameKey, game)
      .RequestAsync().ConfigureAwait(false);
    return found == null ? [] : found.Select(x => new SteamFoundLobby(x.Id, x.GetData(NameKey), x.MemberCount, x.MaxMembers)).ToArray();
  }
}
