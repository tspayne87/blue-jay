using BlueJay.Networking.Connectors;
using BlueJay.Networking.Steam.Internal;
using BlueJay.Networking.Steam.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Networking.Steam;

/// <summary>
/// Registers the Steam services
/// </summary>
public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Adds the Steam session and services. The session stays owned by the caller, who disposes it after the game. Add
  /// <see cref="Systems.SteamSystem"/> to each view that uses Steam
  /// </summary>
  /// <param name="collection">The service collection</param>
  /// <param name="session">The session from <see cref="SteamSession.Start"/></param>
  /// <returns>Will return the collection</returns>
  public static IServiceCollection AddBlueJaySteam(this IServiceCollection collection, SteamSession session)
  {
    ArgumentNullException.ThrowIfNull(session);
    return collection
      .AddSingleton(session)
      .AddSingleton<ISteamSession>(session)
      .AddSingleton<ISteamStatsApi, FacepunchSteamStatsApi>()
      .AddSingleton<ISteamStats, SteamStats>()
      .AddSingleton<ISteamCloudApi, FacepunchSteamCloudApi>()
      .AddSingleton<ISteamCloud, SteamCloud>()
      .AddSingleton<ISteamFriendsApi, FacepunchSteamFriendsApi>()
      .AddScoped<SteamRequests>()
      .AddScoped<ISteamFriends, SteamFriends>()
      .AddSingleton<ISteamLeaderboardsApi, FacepunchSteamLeaderboardsApi>()
      .AddScoped<ISteamLeaderboards, SteamLeaderboards>();
  }

  /// <summary>
  /// Lets <see cref="INetworkPeer"/> host and join over Steam, and <see cref="INetworkDirectory"/> search and invite. Needs
  /// <see cref="AddBlueJaySteam"/> and <see cref="Networking.ServiceCollectionExtensions.AddBlueJayNetworking"/>. Without Steam the
  /// connector is not available, and the game can use another one
  /// </summary>
  /// <remarks>
  /// In each view add <see cref="Systems.SteamSystem"/> before <see cref="Networking.Systems.NetworkSystem"/>
  /// </remarks>
  /// <param name="collection">The service collection</param>
  /// <returns>Will return the collection</returns>
  public static IServiceCollection AddSteamNetworking(this IServiceCollection collection)
    => collection
      .AddSingleton<ISteamLobbyApi, FacepunchSteamLobbyApi>()
      .AddSingleton<ISteamSocketsApi, FacepunchSteamSocketsApi>()
      .AddSingleton<INetworkConnector, SteamConnector>();
}
