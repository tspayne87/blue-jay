namespace BlueJay.Networking.Steam;

/// <summary>
/// The game's connection to Steam, shared by every view. When Steam is not available the values are empty, nothing throws
/// </summary>
public interface ISteamSession
{
  /// <summary>
  /// The state of the connection
  /// </summary>
  SteamStatus Status { get; }

  /// <summary>
  /// Why Steam is not available, null while it is
  /// </summary>
  string? StatusMessage { get; }

  /// <summary>
  /// If Steam can be used
  /// </summary>
  bool IsReady { get; }

  /// <summary>
  /// The app id the session was started with
  /// </summary>
  uint AppId { get; }

  /// <summary>
  /// The user signed in to Steam
  /// </summary>
  SteamUserId UserId { get; }

  /// <summary>
  /// The user's display name, empty when Steam is not available
  /// </summary>
  string UserName { get; }

  /// <summary>
  /// The language picked for the game in Steam, such as "english", empty when Steam is not available
  /// </summary>
  string Language { get; }

  /// <summary>
  /// If the Steam client is connected to Steam's servers
  /// </summary>
  bool IsConnected { get; }

  /// <summary>
  /// If the Steam overlay is open over the game
  /// </summary>
  bool IsOverlayActive { get; }
}
