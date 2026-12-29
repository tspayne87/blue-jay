using BlueJay.Networking;

namespace BlueJay.Shared.Games.Zones.Messages
{
  /// <summary>
  /// The host takes everyone back to the lobby
  /// </summary>
  public sealed record MatchEnded : INetworkMessage<MatchEnded>
  {
    /// <inheritdoc />
    public void Write(NetworkWriter writer) { }

    /// <inheritdoc />
    public static MatchEnded Read(NetworkReader reader) => new();
  }
}
