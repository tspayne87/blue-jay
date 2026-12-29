using System;
using BlueJay.Common.Systems;
using BlueJay.Component.System;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Interfaces;
using BlueJay.Networking;
using BlueJay.Shared.Components;
using BlueJay.Shared.Games.Zones;
using BlueJay.UI;
using BlueJay.UI.Component;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;

namespace BlueJay.Shared.Views
{
  /// <summary>
  /// Where players meet before a match of zones
  /// </summary>
  public class LobbyView : ZoneNetworkView
  {
    /// <summary>
    /// Constructor to inject the network
    /// </summary>
    /// <param name="peer">This player's side of the network</param>
    public LobbyView(INetworkPeer peer)
      : base(peer) { }

    /// <inheritdoc />
    protected override void ConfigureProvider(IServiceProvider serviceProvider)
    {
      base.ConfigureProvider(serviceProvider);

      serviceProvider.AddSystem<ViewportSystem>();
      serviceProvider.AddSystem<ClearSystem>(Color.White);
      serviceProvider.AddUISystems();
      serviceProvider.AddUIMouseSupport();
      serviceProvider.AddUIKeyboardSupport();
      serviceProvider.AddUITouchSupport();
      serviceProvider.AddUIComponentSystems();
      serviceProvider.AddUIRenderSystems();
      serviceProvider.AttachComponent<LobbyViewComponent>();

      // The match started, or this player joined one
      var match = serviceProvider.GetRequiredService<ZoneMatch>();
      var views = serviceProvider.GetRequiredService<IViewCollection>();
      serviceProvider.AddEventListener<MatchChangedEvent>(evt =>
      {
        if (match.IsRunning)
          views.SetCurrent<ZonesView>();
        return true;
      });
    }

    /// <summary>
    /// Shows what changed while another view was running
    /// </summary>
    public override void Enter() => ServiceProvider.GetRequiredService<IEventQueue>().DispatchEvent(new MatchChangedEvent());
  }
}
