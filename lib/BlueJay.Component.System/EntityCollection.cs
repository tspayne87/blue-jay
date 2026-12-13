using BlueJay.Component.System.Interfaces;
using BlueJay.Events.Interfaces;

namespace BlueJay.Component.System
{
  /// <summary>
  /// Creates, adds and removes the entities of a view
  /// </summary>
  internal class EntityCollection : IEntityCollection
  {
    /// <summary>
    /// The last id given out, shared by every view so ids stay unique across the game
    /// </summary>
    private static long _nextId = 0;

    /// <summary>
    /// The event queue of the view the entities belong to
    /// </summary>
    private readonly IEventQueue _events;

    /// <summary>
    /// The layers of the view
    /// </summary>
    private readonly ILayers _layers;

    /// <summary>
    /// Constructor meant to inject the services entities need
    /// </summary>
    /// <param name="events">The event queue of the view the entities belong to</param>
    /// <param name="layers">The layers of the view</param>
    public EntityCollection(IEventQueue events, ILayers layers)
    {
      _events = events;
      _layers = layers;
    }

    /// <inheritdoc />
    public IEntity Create()
      => new Entity(_events) { Id = Interlocked.Increment(ref _nextId) };

    /// <inheritdoc />
    public IEntity Add(IEntity entity, string layer = "", int weight = 0)
    {
      _layers.Add(entity, layer, weight);
      return entity;
    }

    /// <inheritdoc />
    public bool Remove(IEntity entity)
    {
      if (!_layers.Remove(entity))
        return false;
      entity.Dispose();
      return true;
    }

    /// <inheritdoc />
    public void Clear(string? layer = null)
    {
      List<IEntity> removed;
      if (string.IsNullOrWhiteSpace(layer))
      {
        removed = new List<IEntity>();
        foreach (var l in _layers)
          removed.AddRange(l);
        _layers.Clear();
      }
      else if (_layers.Contains(layer))
      {
        removed = new List<IEntity>(_layers[layer]!);
        _layers.Clear(layer);
      }
      else
      {
        return;
      }

      // Dispose after clearing so an entity's dispose can not see a half cleared collection
      foreach (var entity in removed)
        entity.Dispose();
    }

    /// <inheritdoc />
    public void UpdateSort(string layer = "")
    {
      if (_layers.Contains(layer))
      {
        _layers[layer]!.UpdateSort();
        return;
      }

      if (string.IsNullOrWhiteSpace(layer))
        foreach (var l in _layers)
          l.UpdateSort();
    }
  }
}
