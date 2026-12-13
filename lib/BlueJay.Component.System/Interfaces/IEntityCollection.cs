namespace BlueJay.Component.System.Interfaces
{
  /// <summary>
  /// Creates, adds and removes the entities of the view it belongs to. The <c>IServiceProvider</c> extensions such as
  /// <c>AddEntity</c> and <c>RemoveEntity</c> go through it, classes should take it in their constructor instead
  /// </summary>
  public interface IEntityCollection
  {
    /// <summary>
    /// Creates an entity with its own id that is not in any layer yet
    /// </summary>
    /// <returns>Will return the new entity</returns>
    IEntity Create();

    /// <summary>
    /// Adds an entity to a layer, or moves it there if it is already in another one
    /// </summary>
    /// <param name="entity">The entity to add</param>
    /// <param name="layer">The layer to add it to</param>
    /// <param name="weight">The weight of the layer, only used if the layer does not exist yet</param>
    /// <returns>Will return the entity</returns>
    IEntity Add(IEntity entity, string layer = "", int weight = 0);

    /// <summary>
    /// Removes an entity from its layer and disposes it. Safe while a query is walking the entities
    /// </summary>
    /// <param name="entity">The entity to remove</param>
    /// <returns>Will return false if the entity was not in a layer</returns>
    bool Remove(IEntity entity);

    /// <summary>
    /// Removes and disposes every entity, or every entity of one layer
    /// </summary>
    /// <param name="layer">The layer to clear, null or whitespace clears every layer</param>
    void Clear(string? layer = null);

    /// <summary>
    /// Sorts a layer again after the weights of its entities changed
    /// </summary>
    /// <param name="layer">The layer to sort, empty or whitespace sorts every layer when no layer has that name</param>
    void UpdateSort(string layer = "");
  }
}
