using BlueJay.Networking.Connectors;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Networking.LiteNetLib;

/// <summary>
/// Registers direct connections
/// </summary>
public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Lets <see cref="INetworkPeer"/> host and join by IP address. Needs
  /// <see cref="Networking.ServiceCollectionExtensions.AddBlueJayNetworking"/>
  /// </summary>
  /// <remarks>
  /// Direct connections are not encrypted, and do not prove who a player is. When a host leaves the others connect to the next one, so
  /// they get to know that player's IP address
  /// </remarks>
  /// <param name="collection">The service collection</param>
  /// <param name="options">The port and timeouts, null for the defaults</param>
  /// <returns>Will return the collection</returns>
  public static IServiceCollection AddLiteNetLibNetworking(this IServiceCollection collection, LiteNetLibOptions? options = null)
    => collection
      .AddSingleton(options ?? new LiteNetLibOptions())
      .AddSingleton<INetworkConnector, LiteNetLibConnector>();
}
