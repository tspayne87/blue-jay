using System;
using BlueJay.Common.Events;
using BlueJay.Common.Events.Mouse;
using BlueJay.Common.Events.Touch;
using BlueJay.Common.Systems;
using BlueJay.Component.System;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Interfaces;
using BlueJay.Networking;
using BlueJay.Shared.Components;
using BlueJay.Shared.Games.Zones;
using BlueJay.Shared.Games.Zones.EventListeners;
using BlueJay.Shared.Games.Zones.Factories;
using BlueJay.Shared.Games.Zones.Systems;
using BlueJay.UI;
using BlueJay.UI.Component;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;

namespace BlueJay.Shared.Views
{
  /// <summary>
  /// A match of zones, a small turn-based game over the network. Also works for one player without a session
  /// </summary>
  public class ZonesView : ZoneNetworkView
  {
    /// <summary>
    /// Constructor to inject the network
    /// </summary>
    /// <param name="peer">This player's side of the network</param>
    public ZonesView(INetworkPeer peer)
      : base(peer) { }

    /// <inheritdoc />
    protected override void ConfigureProvider(IServiceProvider serviceProvider)
    {
      base.ConfigureProvider(serviceProvider);

      serviceProvider.AddSystem<ViewportSystem>();
      serviceProvider.AddSystem<ClearSystem>(Color.White);
      serviceProvider.AddUISystems();
      serviceProvider.AddUIMouseSupport();
      serviceProvider.AddUITouchSupport();
      serviceProvider.AddUIComponentSystems();
      serviceProvider.AddSystem<ZoneRenderingSystem>();
      serviceProvider.AddUIRenderSystems();

      serviceProvider.GetRequiredService<IEntityCollection>().AddZoneGrid();
      serviceProvider.AddEventListener<ZoneBoundsListener, ViewportChangeEvent>();
      serviceProvider.AttachComponent<ZonesViewComponent>();

      var selector = serviceProvider.GetRequiredService<ZoneSelector>();
      serviceProvider.AddEventListener<MouseUpEvent>(evt =>
      {
        if (evt.Button == MouseEvent.ButtonType.Left)
          selector.Select(evt.Position);
        return true;
      });
      serviceProvider.AddEventListener<TouchUpEvent>(evt =>
      {
        selector.Select(evt.Position.ToPoint());
        return true;
      });

      // The host ended the match, or the session is gone
      var match = serviceProvider.GetRequiredService<ZoneMatch>();
      var views = serviceProvider.GetRequiredService<IViewCollection>();
      serviceProvider.AddEventListener<MatchChangedEvent>(evt =>
      {
        if (!match.IsRunning)
          views.SetCurrent<LobbyView>();
        return true;
      });
    }

    /// <summary>
    /// Shows the match, which was loaded while the lobby was running
    /// </summary>
    public override void Enter() => ServiceProvider.GetRequiredService<IEventQueue>().DispatchEvent(new MatchChangedEvent());
  }
}
