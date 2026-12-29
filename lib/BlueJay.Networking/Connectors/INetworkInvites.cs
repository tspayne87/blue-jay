namespace BlueJay.Networking.Connectors;

/// <summary>
/// For an <see cref="INetworkConnector"/> whose players can invite each other. Called from the game thread only
/// </summary>
public interface INetworkInvites
{
  /// <summary>
  /// The address of the session the game was started for, without the connector's name. Null when it was started normally
  /// </summary>
  string? LaunchAddress { get; }

  /// <summary>
  /// Lets the player pick who to invite
  /// </summary>
  /// <param name="address">The address of the session the player is in, without the connector's name</param>
  /// <returns>Will return false if that is not possible right now</returns>
  bool OpenInvite(string address);

  /// <summary>
  /// Takes the invite the player accepted last, called every frame
  /// </summary>
  /// <returns>Will return the address to join, without the connector's name, or null if there is nothing new</returns>
  string? TakeAccepted();
}
