using BlueJay.Events.Interfaces;

namespace BlueJay.Networking;

/// <summary>
/// A registered type of message, see <see cref="ServiceCollectionExtensions.AddNetworkMessage{T}"/>
/// </summary>
public abstract class NetworkMessageType
{
  /// <summary>
  /// The number that stands for the type in a packet
  /// </summary>
  public ushort Id { get; }

  /// <summary>
  /// Who may send it
  /// </summary>
  public NetworkRule Rule { get; }

  /// <summary>
  /// How it travels
  /// </summary>
  public Delivery Delivery { get; }

  /// <summary>
  /// The type of the message
  /// </summary>
  public abstract Type Type { get; }

  /// <summary>
  /// Creates a type of message
  /// </summary>
  private protected NetworkMessageType(ushort id, NetworkRule rule, Delivery delivery)
  {
    Id = id;
    Rule = rule;
    Delivery = delivery;
  }

  /// <summary>
  /// Sends the messages of this type a view dispatches
  /// </summary>
  /// <param name="queue">The view's event queue</param>
  /// <param name="peer">What sends them</param>
  internal abstract void Listen(IEventQueue queue, NetworkPeer peer);

  /// <summary>
  /// Reads a message that came in. Throws when the data makes no sense
  /// </summary>
  /// <param name="reader">The data</param>
  /// <param name="sender">Who sent it</param>
  /// <returns>Will return the event to dispatch</returns>
  internal abstract object Read(NetworkReader reader, NetworkPlayer sender);
}

/// <summary>
/// The registration of one type
/// </summary>
/// <typeparam name="T">The type of the message</typeparam>
internal sealed class NetworkMessageType<T>(ushort id, NetworkRule rule, Delivery delivery) : NetworkMessageType(id, rule, delivery)
  where T : INetworkMessage<T>
{
  /// <inheritdoc />
  public override Type Type => typeof(T);

  /// <inheritdoc />
  internal override void Listen(IEventQueue queue, NetworkPeer peer)
    => queue.AddEventListener<NetworkMessage<T>>(message => peer.OnDispatched(this, message), int.MinValue);

  /// <inheritdoc />
  internal override object Read(NetworkReader reader, NetworkPlayer sender)
  {
    var data = T.Read(reader);
    if (reader.Remaining > 0)
      throw new InvalidDataException($"{typeof(T).Name}.Read left {reader.Remaining} bytes");
    return new NetworkMessage<T>(data, MessageReceiver.Everyone) { Sender = sender, IsReceived = true };
  }
}
