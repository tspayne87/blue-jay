using BlueJay.Networking;

namespace BlueJay.Shared.Games.Zones.Messages
{
  /// <summary>
  /// The host tells everyone that a zone was placed. Whose turn it is next and the scores follow from it, so they are not sent
  /// </summary>
  /// <param name="Cell">The number of the cell</param>
  /// <param name="PlayerId">The player who placed it. The sender is always the host</param>
  public sealed record AddZone(byte Cell, int PlayerId) : INetworkMessage<AddZone>
  {
    /// <inheritdoc />
    public void Write(NetworkWriter writer)
    {
      writer.Write(Cell);
      writer.Write(PlayerId);
    }

    /// <inheritdoc />
    public static AddZone Read(NetworkReader reader) => new(reader.ReadByte(), reader.ReadInt32());
  }
}
