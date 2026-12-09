using System.Collections;
using BlueJay.Component.System.Interfaces;

namespace BlueJay.Component.System;

internal class Query : IQuery
{
  /// <summary>
  /// The internal collection of entities
  /// </summary>
  private readonly ILayers _layers;

  /// <summary>
  /// The key we are looking for in the entities
  /// </summary>
  private readonly AddonKey _key;

  /// <summary>
  /// The layers we are filtering on, empty means every layer
  /// </summary>
  private readonly string[] _filterOnLayers;

  /// <summary>
  /// The layers we are excluding
  /// </summary>
  private readonly string[] _layersToExclude;

  /// <summary>
  /// Whether to include inactive entities in the query
  /// </summary>
  private readonly bool _includeInactive;

  /// <summary>
  /// The layers this query walks, resolved once per change to the layer collection
  /// </summary>
  private Layer[] _resolvedLayers = [];

  /// <summary>
  /// The layer collection version the resolved layers were built from
  /// </summary>
  private int _resolvedVersion = -1;

  /// <summary>
  /// Constructor to build out the query
  /// </summary>
  /// <param name="layers">The internal collection of entities</param>
  /// <param name="key">The key we are looking for in the entities</param>
  /// <param name="filterOnLayers">The layers we are filtering on</param>
  /// <param name="layersToExclude">The layers we are excluding</param>
  /// <param name="includeInactive">Whether to include inactive entities in the query</param>
  public Query(ILayers layers, AddonKey key, string[]? filterOnLayers = null, string[]? layersToExclude = null, bool includeInactive = false)
  {
    _layers = layers;
    _key = key;
    _filterOnLayers = filterOnLayers ?? [];
    _layersToExclude = layersToExclude ?? [];
    _includeInactive = includeInactive;
  }

  /// <inheritdoc />
  public QueryEnumerator GetEnumerator() => new QueryEnumerator(ResolveLayers(), _key, _includeInactive);

  /// <inheritdoc />
  IEnumerator<IEntity> IEnumerable<IEntity>.GetEnumerator() => GetEnumerator();

  /// <inheritdoc />
  IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

  /// <inheritdoc />
  public IQuery WhereLayer(params string[] layers)
    => new Query(_layers, _key, [.. layers, .. _filterOnLayers], _layersToExclude, _includeInactive);

  /// <inheritdoc />
  public IQuery ExcludeLayer(params string[] layers)
    => new Query(_layers, _key, _filterOnLayers, [.. layers, .. _layersToExclude], _includeInactive);

  /// <inheritdoc />
  public IQuery IncludeInactive()
    => new Query(_layers, _key, _filterOnLayers, _layersToExclude, true);

  /// <summary>
  /// Gets the layers this query should walk, only rebuilding them when a layer has been added
  /// </summary>
  /// <returns>The filtered layers ordered by weight</returns>
  private Layer[] ResolveLayers()
  {
    var version = _layers.Version;
    if (version == _resolvedVersion)
      return _resolvedLayers;

    var ordered = _layers.Ordered ?? [];
    if (_filterOnLayers.Length == 0 && _layersToExclude.Length == 0)
    {
      // No filters, share the collection's array instead of copying it
      _resolvedLayers = ordered;
    }
    else
    {
      _resolvedLayers = ordered
        .Where(x => _filterOnLayers.Length == 0 || Array.IndexOf(_filterOnLayers, x.Id) >= 0)
        .Where(x => Array.IndexOf(_layersToExclude, x.Id) < 0)
        .ToArray();
    }
    _resolvedVersion = version;
    return _resolvedLayers;
  }
}

internal class AllQuery : Query, IQuery
{
  public AllQuery(ILayers layers)
    : base(layers, 0) { }
}

internal class Query<A1> : Query, IQuery<A1>
  where A1 : struct, IAddon
{
  public Query(ILayers layers)
    : base(layers, KeyHelper.Create<A1>()) { }
}

internal class Query<A1, A2> : Query, IQuery<A1, A2>
  where A1 : struct, IAddon
  where A2 : struct, IAddon
{
  public Query(ILayers layers)
    : base(layers, KeyHelper.Create<A1, A2>()) { }
}

internal class Query<A1, A2, A3> : Query, IQuery<A1, A2, A3>
  where A1 : struct, IAddon
  where A2 : struct, IAddon
  where A3 : struct, IAddon
{
  public Query(ILayers layers)
    : base(layers, KeyHelper.Create<A1, A2, A3>()) { }
}

internal class Query<A1, A2, A3, A4> : Query, IQuery<A1, A2, A3, A4>
  where A1 : struct, IAddon
  where A2 : struct, IAddon
  where A3 : struct, IAddon
  where A4 : struct, IAddon
{
  public Query(ILayers layers)
    : base(layers, KeyHelper.Create<A1, A2, A3, A4>()) { }
}

internal class Query<A1, A2, A3, A4, A5> : Query, IQuery<A1, A2, A3, A4, A5>
  where A1 : struct, IAddon
  where A2 : struct, IAddon
  where A3 : struct, IAddon
  where A4 : struct, IAddon
  where A5 : struct, IAddon
{
  public Query(ILayers layers)
    : base(layers, KeyHelper.Create<A1, A2, A3, A4, A5>()) { }
}

internal class Query<A1, A2, A3, A4, A5, A6> : Query, IQuery<A1, A2, A3, A4, A5, A6>
  where A1 : struct, IAddon
  where A2 : struct, IAddon
  where A3 : struct, IAddon
  where A4 : struct, IAddon
  where A5 : struct, IAddon
  where A6 : struct, IAddon
{
  public Query(ILayers layers)
    : base(layers, KeyHelper.Create<A1, A2, A3, A4, A5, A6>()) { }
}

internal class Query<A1, A2, A3, A4, A5, A6, A7> : Query, IQuery<A1, A2, A3, A4, A5, A6, A7>
  where A1 : struct, IAddon
  where A2 : struct, IAddon
  where A3 : struct, IAddon
  where A4 : struct, IAddon
  where A5 : struct, IAddon
  where A6 : struct, IAddon
  where A7 : struct, IAddon
{
  public Query(ILayers layers)
    : base(layers, KeyHelper.Create<A1, A2, A3, A4, A5, A6, A7>()) { }
}

internal class Query<A1, A2, A3, A4, A5, A6, A7, A8> : Query, IQuery<A1, A2, A3, A4, A5, A6, A7, A8>
  where A1 : struct, IAddon
  where A2 : struct, IAddon
  where A3 : struct, IAddon
  where A4 : struct, IAddon
  where A5 : struct, IAddon
  where A6 : struct, IAddon
  where A7 : struct, IAddon
  where A8 : struct, IAddon
{
  public Query(ILayers layers)
    : base(layers, KeyHelper.Create<A1, A2, A3, A4, A5, A6, A7, A8>()) { }
}

internal class Query<A1, A2, A3, A4, A5, A6, A7, A8, A9> : Query, IQuery<A1, A2, A3, A4, A5, A6, A7, A8, A9>
  where A1 : struct, IAddon
  where A2 : struct, IAddon
  where A3 : struct, IAddon
  where A4 : struct, IAddon
  where A5 : struct, IAddon
  where A6 : struct, IAddon
  where A7 : struct, IAddon
  where A8 : struct, IAddon
  where A9 : struct, IAddon
{
  public Query(ILayers layers)
    : base(layers, KeyHelper.Create<A1, A2, A3, A4, A5, A6, A7, A8, A9>()) { }
}

internal class Query<A1, A2, A3, A4, A5, A6, A7, A8, A9, A10> : Query, IQuery<A1, A2, A3, A4, A5, A6, A7, A8, A9, A10>
  where A1 : struct, IAddon
  where A2 : struct, IAddon
  where A3 : struct, IAddon
  where A4 : struct, IAddon
  where A5 : struct, IAddon
  where A6 : struct, IAddon
  where A7 : struct, IAddon
  where A8 : struct, IAddon
  where A9 : struct, IAddon
  where A10 : struct, IAddon
{
  public Query(ILayers layers)
    : base(layers, KeyHelper.Create<A1, A2, A3, A4, A5, A6, A7, A8, A9, A10>()) { }
}