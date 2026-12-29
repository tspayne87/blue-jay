using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BlueJay.Networking;

/// <summary>
/// Registers the networking services
/// </summary>
public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Adds <see cref="INetworkPeer"/> and <see cref="INetworkDirectory"/>. To connect they need at least one connector, added by that connector's own package. Register the
  /// game's messages with <see cref="AddNetworkMessage{T}"/>, and add <see cref="Systems.NetworkSystem"/> to each view that uses them
  /// </summary>
  /// <param name="collection">The service collection</param>
  /// <param name="options">The game's settings</param>
  /// <returns>Will return the collection</returns>
  public static IServiceCollection AddBlueJayNetworking(this IServiceCollection collection, NetworkOptions options)
  {
    ArgumentNullException.ThrowIfNull(options);
    collection.TryAddSingleton(TimeProvider.System);
    return collection
      .AddSingleton(options)
      .AddSingleton<NetworkPeer>()
      .AddSingleton<INetworkPeer>(provider => provider.GetRequiredService<NetworkPeer>())
      .AddSingleton<NetworkDirectory>()
      .AddSingleton<INetworkDirectory>(provider => provider.GetRequiredService<NetworkDirectory>());
  }

  /// <summary>
  /// Registers a type of message, so that every <see cref="NetworkMessage{T}"/> of it that is dispatched gets sent
  /// </summary>
  /// <typeparam name="T">The type of the message</typeparam>
  /// <param name="collection">The service collection</param>
  /// <param name="id">The number that stands for the type, different for each. It has to be the same for everyone, so when it changes
  /// also change <see cref="NetworkOptions.GameVersion"/></param>
  /// <param name="rule">Who may send it</param>
  /// <param name="delivery">How it travels</param>
  /// <returns>Will return the collection</returns>
  public static IServiceCollection AddNetworkMessage<T>(
    this IServiceCollection collection, ushort id, NetworkRule rule = NetworkRule.Anyone, Delivery delivery = Delivery.Reliable)
    where T : INetworkMessage<T>
    => collection.AddSingleton<NetworkMessageType>(new NetworkMessageType<T>(id, rule, delivery));
}
