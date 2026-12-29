namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// A lobby found by a search
/// </summary>
internal readonly record struct SteamFoundLobby(ulong Id, string Name, int Members, int MaxMembers);

/// <summary>
/// A player in a lobby
/// </summary>
/// <param name="Id">The Steam id</param>
/// <param name="HostTurn">What the player gave <see cref="ISteamLobbyApi.SetHostTurn"/>, 0 if nothing</param>
internal readonly record struct SteamLobbyMember(ulong Id, int HostTurn);

/// <summary>
/// Steam's lobbies, only to be used while Steam is available. Facepunch's classes are static, this lets tests replace them. The tasks
/// can finish on any thread
/// </summary>
internal interface ISteamLobbyApi
{
  /// <summary>
  /// What the game was started with, by Steam too
  /// </summary>
  string LaunchArguments { get; }

  /// <summary>
  /// Makes a lobby nobody can see yet, and enters it
  /// </summary>
  /// <param name="maxMembers">The most players in it</param>
  /// <returns>Will return its id, 0 if that failed</returns>
  Task<ulong> CreateAsync(int maxMembers);

  /// <summary>
  /// Enters a lobby
  /// </summary>
  /// <returns>Will return why that was not possible, null if it was</returns>
  Task<SessionReason?> JoinAsync(ulong lobby);

  /// <summary>
  /// Leaves a lobby. If the player owned it Steam gives it to another member
  /// </summary>
  void Leave(ulong lobby);

  /// <summary>
  /// The one member that can change a lobby, 0 if that is not known
  /// </summary>
  ulong GetOwner(ulong lobby);

  /// <summary>
  /// Makes another member the owner, only as the owner. Takes a moment
  /// </summary>
  void SetOwner(ulong lobby, ulong user);

  /// <summary>
  /// The players in a lobby this player is in too
  /// </summary>
  SteamLobbyMember[] GetMembers(ulong lobby);

  /// <summary>
  /// Tells the others in a lobby that this player hosts. Every member can do this, not only the owner
  /// </summary>
  /// <param name="lobby">The lobby</param>
  /// <param name="turn">Higher than that of every host before, as one that vanished can still be in the lobby for a while</param>
  void SetHostTurn(ulong lobby, int turn);

  /// <summary>
  /// Names a lobby and says which game it is for, only as the owner
  /// </summary>
  /// <param name="lobby">The lobby</param>
  /// <param name="game">What <see cref="SearchAsync"/> looks for</param>
  /// <param name="name">The name others see</param>
  void Describe(ulong lobby, string game, string name);

  /// <summary>
  /// Changes who can find a lobby, only as the owner
  /// </summary>
  void SetVisibility(ulong lobby, SessionVisibility visibility);

  /// <summary>
  /// Changes if anyone can still enter a lobby, only as the owner
  /// </summary>
  void SetJoinable(ulong lobby, bool joinable);

  /// <summary>
  /// Opens Steam's window to invite friends to a lobby
  /// </summary>
  void OpenInvite(ulong lobby);

  /// <summary>
  /// Looks for public lobbies with room, anywhere in the world
  /// </summary>
  /// <param name="game">What <see cref="Describe"/> was given</param>
  Task<SteamFoundLobby[]> SearchAsync(string game);
}
