#if STEAM
using System;
using BlueJay.Common.Systems;
using BlueJay.Events;
using BlueJay.Shared.Components;
using BlueJay.Shared.Games.Steam.EventListeners;
using BlueJay.Networking.Steam;
using BlueJay.Networking.Steam.Events;
using BlueJay.Networking.Steam.Services;
using BlueJay.Networking.Steam.Systems;
using BlueJay.UI;
using BlueJay.UI.Component;
using BlueJay.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;

namespace BlueJay.Shared.Views
{
  /// <summary>
  /// Sample of the Steam library, works without Steam too
  /// </summary>
  public class SteamView : View
  {
    /// <summary>
    /// Configuration method is meant to add in all the systems that this game will use and bootstrap the game with entities
    /// that will be used by the game and its systems
    /// </summary>
    /// <param name="serviceProvider">The service provider we need to add the entities and systems to</param>
    protected override void ConfigureProvider(IServiceProvider serviceProvider)
    {
      // Runs Steam's callbacks, every view that uses Steam needs it
      serviceProvider.AddSystem<SteamSystem>();

      serviceProvider.AddSystem<ViewportSystem>();
      serviceProvider.AddSystem<ClearSystem>(Color.White);
      serviceProvider.AddUISystems();
      serviceProvider.AddUIMouseSupport();
      serviceProvider.AddUIKeyboardSupport();
      serviceProvider.AddUITouchSupport();
      serviceProvider.AddUIComponentSystems();

      // Draws the avatar, the UI draws itself
      serviceProvider.AddSystem<RenderingSystem>();
      serviceProvider.AddUIRenderSystems();

      serviceProvider.AddEventListener<AvatarLoadedEventListener, SteamAvatarLoadedEvent>();
      serviceProvider.AttachComponent<SteamViewComponent>();

      var session = serviceProvider.GetRequiredService<ISteamSession>();
      serviceProvider.GetRequiredService<ISteamFriends>().RequestAvatar(session.UserId);
    }
  }
}
#endif
