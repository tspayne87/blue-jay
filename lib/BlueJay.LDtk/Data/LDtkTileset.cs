using BlueJay.Core.Container;
using Microsoft.Xna.Framework;

namespace BlueJay.LDtk.Data;

/// <summary>
/// A tileset of a loaded LDtk project
/// </summary>
internal sealed class LDtkTileset : ILDtkTileset
{
  private readonly LDtkProject _project;
  private Dictionary<int, string>? _customData;
  private Dictionary<int, List<string>>? _enumTags;

  /// <summary>
  /// The tileset as read from the file
  /// </summary>
  public TilesetDefinition Definition { get; }

  /// <inheritdoc />
  public string Identifier => Definition.Identifier;

  /// <inheritdoc />
  public long Uid => Definition.Uid;

  /// <inheritdoc />
  public int TileSize => (int)Definition.TileGridSize;

  /// <inheritdoc />
  public Point Cells => new Point((int)Definition.CWid, (int)Definition.CHei);

  /// <inheritdoc />
  public IReadOnlyList<string> Tags => Definition.Tags ?? [];

  /// <summary>
  /// Constructor to wrap a tileset
  /// </summary>
  /// <param name="project">The project the tileset belongs to</param>
  /// <param name="definition">The tileset as read from the file</param>
  public LDtkTileset(LDtkProject project, TilesetDefinition definition)
  {
    _project = project;
    Definition = definition ?? throw new ArgumentNullException(nameof(definition));
  }

  /// <inheritdoc />
  public Rectangle GetSourceRectangle(int tileId)
  {
    var columns = Math.Max(1, (int)Definition.CWid);
    var step = TileSize + (int)Definition.Spacing;
    var padding = (int)Definition.Padding;
    return new Rectangle(padding + tileId % columns * step, padding + tileId / columns * step, TileSize, TileSize);
  }

  /// <inheritdoc />
  public string? GetCustomData(int tileId)
  {
    _customData ??= (Definition.CustomData ?? []).Where(x => x != null).ToDictionary(x => (int)x.TileId, x => x.Data);
    return _customData.TryGetValue(tileId, out var data) ? data : null;
  }

  /// <inheritdoc />
  public IReadOnlyList<string> GetEnumTags(int tileId)
  {
    if (_enumTags == null)
    {
      _enumTags = new Dictionary<int, List<string>>();
      foreach (var tag in Definition.EnumTags ?? [])
      {
        foreach (var id in tag?.TileIds ?? [])
        {
          if (!_enumTags.TryGetValue((int)id, out var values))
            _enumTags[(int)id] = values = new List<string>();
          values.Add(tag!.EnumValueId);
        }
      }
    }
    return _enumTags.TryGetValue(tileId, out var tags) ? tags : [];
  }

  /// <inheritdoc />
  public bool HasEnumTag(int tileId, string enumValue)
    => GetEnumTags(tileId).Contains(enumValue);

  /// <inheritdoc />
  public ITexture2DContainer Load()
    => _project.LoadTileset(Definition);
}
