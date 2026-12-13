using BlueJay.Shared.Games.Breakout.Addons;
using BlueJay.Component.System;
using BlueJay.Component.System.Interfaces;
using Microsoft.Xna.Framework;
using System;
using BlueJay.Common.Addons;

namespace BlueJay.Shared.Games.Breakout.Factories
{
  public static class PaddleFactory
  {
    /// <summary>
    /// Factory is meant to create a paddle entity and add addons to it
    /// </summary>
    /// <param name="entities">The entities of the view</param>
    /// <returns>The entity that was created</returns>
    public static IEntity AddPaddle(this IEntityCollection entities)
    {
      var entity = entities.Add(entities.Create(), LayerNames.PaddleLayer);
      entity.Add(new BoundsAddon(50, 250, 0, 20));
      entity.Add(new TypeAddon(EntityType.Paddle));
      return entity;
    }
  }
}
