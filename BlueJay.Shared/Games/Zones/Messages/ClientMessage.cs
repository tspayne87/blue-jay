using BlueJay.Networking;

namespace BlueJay.Shared.Games.Zones.Messages
{
  /// <summary>
  /// The host tells one player something, such as why a zone was not placed
  /// </summary>
  /// <param name="Text">What to show</param>
  public sealed record ClientMessage(string Text) : INetworkMessage<ClientMessage>
  {
    /// <inheritdoc />
    public void Write(NetworkWriter writer) => writer.Write(Text);

    /// <inheritdoc />
    public static ClientMessage Read(NetworkReader reader) => new(reader.ReadString());
  }
}
