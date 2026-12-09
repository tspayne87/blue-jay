using System.Collections;
using BlueJay.Component.System.Interfaces;

namespace BlueJay.Component.System;

/// <summary>
/// Enumerator to go through the entities in the layer collection based on the key given.
/// </summary>
/// <remarks>
/// This is a struct so that <c>foreach</c> over an <see cref="IQuery"/> does not allocate. Using it through
/// <see cref="IEnumerable{T}"/> (LINQ) boxes a copy, which still works but allocates once per enumeration.
/// </remarks>
public struct QueryEnumerator : IEnumerator<IEntity>
{
  /// <summary>
  /// The layers we are walking, already filtered and ordered by weight
  /// </summary>
  private readonly Layer[] _layers;

  /// <summary>
  /// The key we are looking for in the entities
  /// </summary>
  private readonly AddonKey _key;

  /// <summary>
  /// Whether to include inactive entities in the query
  /// </summary>
  private readonly bool _includeInactive;

  /// <summary>
  /// The current layer we are looking at
  /// </summary>
  private int _layerIndex;

  /// <summary>
  /// The current index of the entity in the layer
  /// </summary>
  private int _index;

  /// <summary>
  /// The current entity
  /// </summary>
  private IEntity? _current;

  /// <summary>
  /// Constructor to build out the enumerator
  /// </summary>
  /// <param name="layers">The layers to walk, already filtered and ordered</param>
  /// <param name="key">The key we are looking for in the entities</param>
  /// <param name="includeInactive">Whether to include inactive entities in the query</param>
  internal QueryEnumerator(Layer[] layers, AddonKey key, bool includeInactive)
  {
    _layers = layers;
    _key = key;
    _includeInactive = includeInactive;
    _layerIndex = 0;
    _index = -1;
    _current = null;
  }

  /// <inheritdoc />
  public bool MoveNext()
  {
    var layers = _layers;
    if (layers == null)
      return false;

    while (_layerIndex < layers.Length)
    {
      var layer = layers[_layerIndex];
      // Read the size each step so entities removed while iterating are handled like the previous list indexing
      while (++_index < layer.Size)
      {
        var entity = layer.Items[_index];
        if ((_includeInactive || entity.Active) && entity.MatchKey(_key))
        {
          _current = entity;
          return true;
        }
      }

      ++_layerIndex;
      _index = -1;
    }

    _current = null;
    return false;
  }

  /// <inheritdoc />
  public void Reset()
  {
    _layerIndex = 0;
    _index = -1;
    _current = null;
  }

  /// <inheritdoc />
  public readonly IEntity Current => _current!;

  /// <inheritdoc />
  readonly object IEnumerator.Current => Current;

  /// <inheritdoc />
  public readonly void Dispose() { }
}
