using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Core.Containers;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Component.System
{
  /// <summary>
  /// Helpers to add, move and remove entities through the service provider
  /// </summary>
  public static class ServiceProviderExtensions
  {
    /// <summary>
    /// Method is meant to add an entity to the entity collection and use DI to build out the object so that
    /// services and other DI components can be injected properly into the class
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <param name="layer">The layer id that should be used when adding the entity</param>
    /// <param name="weight">The current weight of the layer being added</param>
    /// <returns>Will return the entity that was created and added to the collection</returns>
    public static IEntity AddEntity(this IServiceProvider provider, string layer = "", int weight = 0)
    {
      var entities = provider.GetRequiredService<IEntityCollection>();
      return entities.Add(entities.Create(), layer, weight);
    }

    /// <summary>
    /// Method is meant to add an entity to the entity collection and use DI to build out the object so that
    /// services and other DI components can be injected properly into the class
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <param name="entity">The entity we are currently adding to the system</param>
    /// <param name="layer">The layer to add the entity to</param>
    /// <param name="weight">The current weight of the layer being added</param>
    /// <returns>Will return the entity that was created and added to the collection</returns>
    public static IEntity AddEntity(this IServiceProvider provider, IEntity entity, string layer = "", int weight = 0)
      => provider.GetRequiredService<IEntityCollection>().Add(entity, layer, weight);

    /// <summary>
    /// Method is meant to move an entity that has already been added into a different layer
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection</param>
    /// <param name="entity">The entity we are moving</param>
    /// <param name="layer">The layer the entity should be moved into</param>
    /// <param name="weight">The weight of the layer, only used if the layer does not exist yet</param>
    /// <returns>Will return the entity that was moved</returns>
    public static IEntity MoveEntity(this IServiceProvider provider, IEntity entity, string layer, int weight = 0)
      => provider.AddEntity(entity, layer, weight);

    /// <summary>
    /// Method is meant to remove the entity from the layer collection and dispose of it
    /// </summary>
    /// <remarks>
    /// This is safe to call while a query is walking the entities, the removed entity will not be visited again
    /// and no other entity will be skipped. Removing an entity that is not in the collection does nothing.
    /// </remarks>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <param name="entity">The entity we would like to remove</param>
    public static void RemoveEntity(this IServiceProvider provider, IEntity entity)
    {
      provider.GetRequiredService<IEntityCollection>().Remove(entity);
    }

    /// <summary>
    /// Method is meant to update the sort order of the entities in the layer, this should be called
    /// if the weights of the entities change and we need to keep the layer sorted.
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <param name="layer">The layer to update the sort order for</param>
    public static void UpdateEntitySort(this IServiceProvider provider, string layer = "")
      => provider.GetRequiredService<IEntityCollection>().UpdateSort(layer);

    /// <summary>
    /// Method is meant to remove all entities from the system or a specific layer
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <param name="layer">The layer to remove data from</param>
    public static void ClearEntities(this IServiceProvider provider, string? layer = null)
      => provider.GetRequiredService<IEntityCollection>().Clear(layer);

    /// <summary>
    /// Add a global sprit font
    /// </summary>
    /// <param name="provider">The view provider we will use to find the collection and build out the object with</param>
    /// <param name="key">The key to use for this font lookup</param>
    /// <param name="font">The font we are anting to save globally</param>
    public static void AddSpriteFont(this IServiceProvider provider, string key, ISpriteFontContainer font)
    {
      provider.GetRequiredService<IFontCollection>()
        .SpriteFonts[key] = font;
    }

    /// <summary>
    /// Add a global texture font
    /// </summary>
    /// <param name="provider">The view provider we will use to find the collection and build out the object with</param>
    /// <param name="key">The key to use for this font lookup</param>
    /// <param name="font">The font we are wanting to save globally</param>
    public static void AddTextureFont(this IServiceProvider provider, string key, TextureFont font)
    {
      provider.GetRequiredService<IFontCollection>()
        .TextureFonts[key] = font;
    }
  }
}
