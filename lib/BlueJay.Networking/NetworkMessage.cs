namespace BlueJay.Networking;

/// <summary>
/// Creates messages to dispatch on the event queue, which sends them
/// </summary>
public static class NetworkMessage
{
  /// <summary>
  /// A message for every player, this one too. The sender's own listeners get it right away. On a client that is before the host has
  /// seen it, so use <see cref="ToHost"/> for anything the host has to decide
  /// </summary>
  /// <param name="data">The message</param>
  public static NetworkMessage<T> ToEveryone<T>(T data) where T : INetworkMessage<T>
    => new(data, MessageReceiver.Everyone);

  /// <summary>
  /// A message only the host gets, usually a request. When this is the host its own listeners get it
  /// </summary>
  /// <param name="data">The message</param>
  public static NetworkMessage<T> ToHost<T>(T data) where T : INetworkMessage<T>
    => new(data, MessageReceiver.Host);

  /// <summary>
  /// A message only one player gets, which can be the local one. Does nothing when they are not in the session anymore
  /// </summary>
  /// <param name="player">Who it is for</param>
  /// <param name="data">The message</param>
  public static NetworkMessage<T> To<T>(NetworkPlayer player, T data) where T : INetworkMessage<T>
  {
    ArgumentNullException.ThrowIfNull(player);
    return new(data, MessageReceiver.Player, player);
  }
}

/// <summary>
/// A message between players, as an event. Dispatch one to send it, and listen for this type to receive them. Listeners get the
/// sender's own messages and those from other computers in the same way
/// </summary>
/// <remarks>
/// It is only sent if <typeparamref name="T"/> was registered with <see cref="ServiceCollectionExtensions.AddNetworkMessage{T}"/>
/// and the view has a <see cref="Systems.NetworkSystem"/>. To send something that was received to someone else, create a new message.
/// </remarks>
/// <typeparam name="T">What is sent</typeparam>
public sealed class NetworkMessage<T>
  where T : INetworkMessage<T>
{
  /// <summary>
  /// What was sent. From another player it can be anything the type allows, so check that it makes sense
  /// </summary>
  public T Data { get; }

  /// <summary>
  /// Who sent it, set before any other listener gets it. The host makes sure of this, so other players cannot fake it
  /// </summary>
  public NetworkPlayer Sender { get; internal set; } = null!;

  /// <summary>
  /// Who gets it
  /// </summary>
  internal MessageReceiver Receiver { get; }

  /// <summary>
  /// The player who gets it, for <see cref="MessageReceiver.Player"/>
  /// </summary>
  internal NetworkPlayer? Player { get; }

  /// <summary>
  /// If it came from another computer, so it does not have to be sent
  /// </summary>
  internal bool IsReceived { get; init; }

  /// <summary>
  /// Creates a message
  /// </summary>
  /// <param name="data">What to send</param>
  /// <param name="receiver">Who gets it</param>
  /// <param name="player">The player who gets it, for <see cref="MessageReceiver.Player"/></param>
  internal NetworkMessage(T data, MessageReceiver receiver, NetworkPlayer? player = null)
  {
    ArgumentNullException.ThrowIfNull(data);
    Data = data;
    Receiver = receiver;
    Player = player;
  }
}

/// <summary>
/// Who gets a message
/// </summary>
internal enum MessageReceiver
{
  /// <summary>
  /// Every player
  /// </summary>
  Everyone,

  /// <summary>
  /// Only the host
  /// </summary>
  Host,

  /// <summary>
  /// Only one player
  /// </summary>
  Player
}
