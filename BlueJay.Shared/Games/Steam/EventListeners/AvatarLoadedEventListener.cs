#if STEAM
using BlueJay.Common.Addons;
using BlueJay.Component.System;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Networking.Steam.Events;
using Microsoft.Xna.Framework;

namespace BlueJay.Shared.Games.Steam.EventListeners
{
  /// <summary>
  /// Puts the player's avatar in the corner of the screen once Steam has loaded it
  /// </summary>
  public class AvatarLoadedEventListener : EventListener<SteamAvatarLoadedEvent>
  {
    /// <summary>
    /// The entities of the view
    /// </summary>
    private readonly IEntityCollection _entities;

    /// <summary>
    /// Constructor to inject the entities the avatar is added to
    /// </summary>
    /// <param name="entities">The entities of the view</param>
    public AvatarLoadedEventListener(IEntityCollection entities)
    {
      _entities = entities;
    }

    /// <summary>
    /// Adds an entity for the avatar. The texture belongs to ISteamFriends, which disposes it with the view
    /// </summary>
    /// <param name="evt">The event that is being processed</param>
    public override void Process(IEvent<SteamAvatarLoadedEvent> evt)
    {
      if (!evt.Data.Success)
        return;

      var entity = _entities.Add(_entities.Create());
      entity.Add(new PositionAddon(new Vector2(10, 10)));
      entity.Add(new SizeAddon(new Size(64, 64)));
      entity.Add(new TextureAddon(evt.Data.Texture));
    }
  }
}
#endif
