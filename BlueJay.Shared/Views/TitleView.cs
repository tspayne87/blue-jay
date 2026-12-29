using Microsoft.Xna.Framework;
using System;
using BlueJay.UI;
using BlueJay.Shared.Components;
using BlueJay.Common.Systems;
using BlueJay.UI.Component;
using BlueJay.UI.Systems;
using BlueJay.Component.System;
using BlueJay.Events;
using BlueJay.Interfaces;
using BlueJay.Networking;
using BlueJay.Networking.Events;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Shared.Views
{
  /// <summary>
  /// The title view to switch between sample games for BlueJay
  /// </summary>
  public class TitleView : ZoneNetworkView
  {
    /// <summary>
    /// Constructor to inject the network
    /// </summary>
    /// <param name="peer">This player's side of the network</param>
    public TitleView(INetworkPeer peer)
      : base(peer) { }

    /// <summary>
    /// Configuration method is meant to add in all the systems that this game will use and bootstrap the game with entities
    /// that will be used by the game and its systems
    /// </summary>
    /// <param name="serviceProvider">The service provider we need to add the entities and systems to</param>
    protected override void ConfigureProvider(IServiceProvider serviceProvider)
    {
      // The network is here too: a host who left still hands the session over for a moment, and invites can come at any time
      base.ConfigureProvider(serviceProvider);
      var views = serviceProvider.GetRequiredService<IViewCollection>();
      serviceProvider.AddEventListener<InviteAcceptedEvent>(evt =>
      {
        views.SetCurrent<LobbyView>();
        return true;
      });

      serviceProvider.AddSystem<GamepadSystem>();

      // Add Processor Systems
      serviceProvider.AddSystem<ViewportSystem>();
      serviceProvider.AddSystem<ClearSystem>(Color.White);
      serviceProvider.AddUISystems();
      serviceProvider.AddUIMouseSupport();
      serviceProvider.AddUIKeyboardSupport();
      serviceProvider.AddUITouchSupport();
      serviceProvider.AddUIComponentSystems();

      serviceProvider.AddUIRenderSystems();
      serviceProvider.AddSystem<FPSSystem>("Default");

      serviceProvider.AttachComponent<TitleViewComponent>();
    }
  }
}
