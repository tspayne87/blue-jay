using BlueJay.Networking;

namespace BlueJay.Shared.Games.Zones.Messages
{
  /// <summary>
  /// A player asks the host to place a zone
  /// </summary>
  /// <param name="Cell">The number of the cell</param>
  public sealed record PlaceZone(byte Cell) : INetworkMessage<PlaceZone>
  {
    /// <inheritdoc />
    public void Write(NetworkWriter writer) => writer.Write(Cell);

    /// <inheritdoc />
    public static PlaceZone Read(NetworkReader reader) => new(reader.ReadByte());
  }
}
