namespace BlueJay.Networking;

/// <summary>
/// Finds sessions to join, and brings others into this one. Not every connector can do this: direct connections cannot, Steam can
/// </summary>
public interface INetworkDirectory
{
  /// <summary>
  /// The names of the connectors that can be used right now, for <see cref="HostOptions.Connector"/>
  /// </summary>
  IReadOnlyList<string> Connectors { get; }

  /// <summary>
  /// If a search is still going on
  /// </summary>
  bool IsSearching { get; }

  /// <summary>
  /// The session the player wanted to join when starting the game, by accepting an invite while it was closed. Null when the game was
  /// started normally. It does not go away after joining, so use it once
  /// </summary>
  NetworkAddress? LaunchAddress { get; }

  /// <summary>
  /// Looks for <see cref="SessionVisibility.Public"/> sessions with every connector that can. Each answers with one
  /// <see cref="Events.SessionsFoundEvent"/>. A connector that is still searching goes on with that
  /// </summary>
  /// <returns>Will return false when no connector can search</returns>
  bool Search();

  /// <summary>
  /// Lets the player pick who to invite to the current session
  /// </summary>
  /// <returns>Will return false without a session, or when its connector has no invites</returns>
  bool OpenInvite();
}
