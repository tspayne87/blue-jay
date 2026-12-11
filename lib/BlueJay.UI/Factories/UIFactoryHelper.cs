using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Container;
using BlueJay.UI.Addons;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Factories
{
  /// <summary>
  /// The addons every UI element gets, shared by the factories so they cannot drift apart
  /// </summary>
  internal static class UIFactoryHelper
  {
    /// <summary>
    /// Adds the common UI addons to an entity that was already added through AddUIEntity
    /// </summary>
    /// <param name="entity">The entity to add the addons to</param>
    /// <param name="parent">The parent of the entity, the entity starts active only if its parent is active</param>
    /// <param name="style">The style of the element</param>
    /// <param name="hoverStyle">The hover style of the element</param>
    /// <param name="texture">The texture to start with, null when the UI generates it</param>
    /// <returns>Will return the entity for chaining</returns>
    public static IEntity AddUIAddons(IEntity entity, IEntity? parent, Style? style, ChildStyle? hoverStyle, ITexture2DContainer? texture = null)
    {
      entity.Active = parent?.Active ?? true;
      entity.Add(new StyleAddon(style, hoverStyle));
      entity.Add(texture == null ? new TextureAddon() : new TextureAddon(texture));
      entity.Add(new PositionAddon());
      // White so the texture is drawn as it was rendered, text color and backgrounds are baked into the texture
      entity.Add(new ColorAddon(Color.White));
      entity.Add(new BoundsAddon());
      return entity;
    }

    /// <summary>
    /// Copies a style so a factory can change it without changing the style the caller passed in
    /// </summary>
    /// <param name="style">The style to copy</param>
    /// <returns>Will return a new style with the same values and parent</returns>
    public static Style Copy(Style? style)
    {
      var copy = new Style();
      if (style != null)
      {
        copy.Merge(style);
        copy.Parent = style.Parent;
      }
      return copy;
    }
  }
}
