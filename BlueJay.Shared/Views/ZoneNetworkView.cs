using System;
using BlueJay.Networking;
using BlueJay.Shared.Games.Zones;
using BlueJay.Views;
#if STEAM
using BlueJay.Component.System;
using BlueJay.Networking.Steam.Systems;
#endif

namespace BlueJay.Shared.Views
{
  /// <summary>
  /// A view that is connected to the network
  /// </summary>
  public abstract class ZoneNetworkView : View
  {
    /// <summary>
    /// This player's side of the network
    /// </summary>
    protected INetworkPeer Peer { get; }

    /// <summary>
    /// Constructor to inject the network
    /// </summary>
    /// <param name="peer">This player's side of the network</param>
    protected ZoneNetworkView(INetworkPeer peer)
    {
      Peer = peer;
    }

    /// <inheritdoc />
    protected override void ConfigureProvider(IServiceProvider serviceProvider)
    {
#if STEAM
      // Before the network, which gets connections and invites from Steam's callbacks
      serviceProvider.AddSystem<SteamSystem>();
#endif
      serviceProvider.AddZoneNetwork();
    }

    /// <summary>
    /// Everything from the network waits until the next view is running
    /// </summary>
    public override void Leave() => Peer.IsReceiving = false;

    /// <summary>
    /// Runs the view. Receiving starts here and not in Enter, as the last view can still be in the middle of its update then, and would
    /// get what is meant for this one
    /// </summary>
    public override void Update()
    {
      Peer.IsReceiving = true;
      base.Update();
    }
  }
}
