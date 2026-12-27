namespace BlueJay.Networking;

/// <summary>
/// Something players send each other. Register it with
/// <see cref="ServiceCollectionExtensions.AddNetworkMessage{T}"/> and send it by dispatching a <see cref="NetworkMessage{T}"/>
/// </summary>
/// <typeparam name="TSelf">The type itself</typeparam>
public interface INetworkMessage<TSelf>
  where TSelf : INetworkMessage<TSelf>
{
  /// <summary>
  /// Writes everything the other side needs
  /// </summary>
  /// <param name="writer">What to write to, only valid during this call</param>
  void Write(NetworkWriter writer);

  /// <summary>
  /// Reads exactly what <see cref="Write"/> wrote, in the same order. It comes from another computer, so anything can be in it. When
  /// this throws the message is dropped and reported as a <see cref="Events.NetworkErrorEvent"/>
  /// </summary>
  /// <param name="reader">What to read from, only valid during this call</param>
  /// <returns>Will return the message</returns>
  static abstract TSelf Read(NetworkReader reader);
}
