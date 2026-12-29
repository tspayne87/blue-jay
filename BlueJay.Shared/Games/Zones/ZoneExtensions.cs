using System;
using BlueJay.Events;
using BlueJay.Networking;
using BlueJay.Networking.Events;
using BlueJay.Networking.Systems;
using BlueJay.Component.System;
using BlueJay.Shared.Games.Zones.EventListeners;
using BlueJay.Shared.Games.Zones.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Shared.Games.Zones
{
  /// <summary>
  /// Registers the game
  /// </summary>
  public static class ZoneExtensions
  {
    /// <summary>
    /// Adds the match and its messages
    /// </summary>
    /// <param name="collection">The service collection</param>
    /// <returns>Will return the collection</returns>
    public static IServiceCollection AddZones(this IServiceCollection collection)
      => collection
        .AddSingleton<ZoneMatch>()
        .AddScoped<ZoneSelector>()
        .AddNetworkMessage<PlaceZone>(1)
        .AddNetworkMessage<AddZone>(2, NetworkRule.HostOnly)
        .AddNetworkMessage<MatchState>(3, NetworkRule.HostOnly)
        .AddNetworkMessage<MatchEnded>(4, NetworkRule.HostOnly)
        .AddNetworkMessage<ClientMessage>(5, NetworkRule.HostOnly);

    /// <summary>
    /// Connects a view to the network. The title, the lobby and the grid use the same listeners, as invites can come in all of them, and
    /// players can join, leave and become the host in the last two. They only change the match, and tell the view with <see cref="MatchChangedEvent"/>
    /// </summary>
    /// <param name="provider">The service provider of the view</param>
    public static void AddZoneNetwork(this IServiceProvider provider)
    {
      provider.AddSystem<NetworkSystem>();
      provider.AddEventListener<PlaceZoneListener, NetworkMessage<PlaceZone>>();
      provider.AddEventListener<AddZoneListener, NetworkMessage<AddZone>>();
      provider.AddEventListener<MatchStateListener, NetworkMessage<MatchState>>();
      provider.AddEventListener<MatchEndedListener, NetworkMessage<MatchEnded>>();
      provider.AddEventListener<PlayerJoinedListener, PlayerJoinedEvent>();
      provider.AddEventListener<PlayerLeftListener, PlayerLeftEvent>();
      provider.AddEventListener<HostChangedListener, HostChangedEvent>();
      provider.AddEventListener<PeerEndedListener, PeerEndedEvent>();
      provider.AddEventListener<PeerFailedListener, PeerFailedEvent>();
      provider.AddEventListener<InviteAcceptedListener, InviteAcceptedEvent>();
    }
  }
}
