using BlueJay.Component.System.Events;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using System.Collections;

namespace BlueJay.Component.System
{
  /// <summary>
  /// The implmentation of the layer collections
  /// </summary>
  internal class Layers : ILayers
  {
    /// <summary>
    /// Service provider needed to generate layers
    /// </summary>
    private readonly IServiceProvider _provider;

    /// <summary>
    /// Lookup of layers by their id
    /// </summary>
    private readonly Dictionary<string, Layer> _lookup;

    /// <summary>
    /// The layers ordered by weight, rebuilt only when a layer is added
    /// </summary>
    private Layer[] _ordered;

    /// <summary>
    /// The layer each entity currently belongs to, this is the source of truth for removals and moves
    /// </summary>
    private readonly Dictionary<IEntity, Layer> _membership;

    /// <inheritdoc />
    public int Count => _ordered.Length;

    /// <inheritdoc />
    public int Version { get; private set; }

    /// <summary>
    /// The event queue of this scope, used to tell listeners when an entity changes layer
    /// </summary>
    private readonly IEventQueue _events;

    /// <inheritdoc />
    public Layer[] Ordered => _ordered;

    /// <inheritdoc />
    public ILayer? this[string id] => _lookup.TryGetValue(id, out var layer) ? layer : null;

    /// <summary>
    /// Constructor meant to inject various services into this collection
    /// </summary>
    /// <param name="provider">The service provider we need to create layers</param>
    /// <param name="events">The event queue of this scope</param>
    public Layers(IServiceProvider provider, IEventQueue events)
    {
      _provider = provider;
      _events = events;
      _lookup = new Dictionary<string, Layer>();
      _membership = new Dictionary<IEntity, Layer>(ReferenceEqualityComparer.Instance);
      _ordered = [];
    }

    /// <inheritdoc />
    public void Add(IEntity entity, string layer = "", int weight = 0)
    {
      if (!_lookup.TryGetValue(layer, out var item))
        item = Add(ActivatorUtilities.CreateInstance<Layer>(_provider, [layer, weight]));

      string? previous = null;
      if (_membership.TryGetValue(entity, out var current))
      {
        if (ReferenceEquals(current, item))
          return; // Already in this layer, do not add it twice
        current.TryRemove(entity);
        previous = current.Id;
      }

      item.Add(entity);
      _membership[entity] = item;
      if (entity is Entity concrete)
        concrete.Layer = layer;
      Changed(entity, previous, item.Id);
    }

    /// <inheritdoc />
    public void Add(string layer, int weight = 0)
    {
      if (!Contains(layer))
        Add(ActivatorUtilities.CreateInstance<Layer>(_provider, [layer, weight]));
    }

    /// <inheritdoc />
    public bool Remove(IEntity entity)
    {
      if (!_membership.Remove(entity, out var layer))
        return false;
      layer.TryRemove(entity);
      Changed(entity, layer.Id, null);
      return true;
    }

    /// <inheritdoc />
    public void Clear()
    {
      _membership.Clear();
      for (var i = 0; i < _ordered.Length; i++)
        Clear(_ordered[i]);
    }

    /// <inheritdoc />
    public void Clear(string layer)
    {
      if (!_lookup.TryGetValue(layer, out var item))
        return;

      foreach (var entity in item)
        _membership.Remove(entity);
      Clear(item);
    }

    /// <inheritdoc />
    public bool Contains(string layer) => _lookup.ContainsKey(layer);

    /// <inheritdoc />
    public IEnumerator<ILayer> GetEnumerator() => ((IEnumerable<ILayer>)_ordered).GetEnumerator();

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => _ordered.GetEnumerator();

    /// <summary>
    /// Empties a layer, telling listeners about each entity that left it
    /// </summary>
    /// <param name="layer">The layer to empty</param>
    private void Clear(Layer layer)
    {
      if (_events.HasListeners<LayerChangeEvent>() && layer.Count > 0)
      {
        var removed = layer.ToArray();
        layer.Clear();
        foreach (var entity in removed)
          _events.DispatchEventNow(new LayerChangeEvent(layer.Id, null), entity);
        return;
      }
      layer.Clear();
    }

    /// <summary>
    /// Tells listeners that an entity changed layer
    /// </summary>
    /// <param name="entity">The entity that changed layer</param>
    /// <param name="previous">The layer it was in, null when it was not in one</param>
    /// <param name="current">The layer it is in now, null when it was removed</param>
    private void Changed(IEntity entity, string? previous, string? current)
    {
      if (_events.HasListeners<LayerChangeEvent>())
        _events.DispatchEventNow(new LayerChangeEvent(previous, current), entity);
    }

    /// <summary>
    /// Method to add a layer to the collection
    /// </summary>
    /// <param name="item">The current item that is being added to the collection</param>
    /// <returns>The layer that was added</returns>
    private Layer Add(Layer item)
    {
      _lookup.Add(item.Id, item);
      // OrderBy is stable so layers with the same weight keep their insertion order
      _ordered = _ordered.Append(item).OrderBy(x => x.Weight).ToArray();
      ++Version;
      return item;
    }
  }
}
