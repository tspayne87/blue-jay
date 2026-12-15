using BlueJay.Core;
using BlueJay.LDtk.Fields;
using Microsoft.Xna.Framework;

namespace BlueJay.LDtk.Data;

/// <summary>
/// An entity of a loaded LDtk project
/// </summary>
internal class LDtkEntityInstance : ILDtkEntityInstance
{
  /// <summary>
  /// The project the entity belongs to
  /// </summary>
  private readonly LDtkProject _project;

  /// <summary>
  /// The fields, read the first time they are asked for, since entity references need every entity of the project
  /// </summary>
  private Field[]? _fields;

  /// <summary>
  /// The entity as read from the file
  /// </summary>
  public EntityInstance Instance { get; }

  /// <summary>
  /// The layer the entity is on
  /// </summary>
  public LDtkLayerInstance Layer { get; }

  /// <inheritdoc />
  public string Identifier => Instance.Identifier;

  /// <inheritdoc />
  public string Iid => Instance.Iid;

  /// <inheritdoc />
  public LDtkTile? Tile
  {
    get
    {
      if (_tileRead)
        return _tile;
      _tileRead = true;

      var rect = Instance.Tile;
      if (rect != null)
        _tile = new LDtkTile(_project.LoadTileset(_project.GetTileset(rect.TilesetUid)), new Rectangle((int)rect.X, (int)rect.Y, (int)rect.W, (int)rect.H));
      return _tile;
    }
  }

  /// <summary>
  /// The editor tile, read the first time it is asked for so its tileset is only loaded when it is used
  /// </summary>
  private LDtkTile? _tile;

  /// <summary>
  /// If <see cref="_tile"/> has been read
  /// </summary>
  private bool _tileRead;

  /// <inheritdoc />
  public Point Size => new Point((int)Instance.Width, (int)Instance.Height);

  /// <inheritdoc />
  public Point Position
  {
    get
    {
      var px = Instance.Px is { Length: >= 2 } p ? new Point((int)p[0], (int)p[1]) : Point.Zero;
      var pivot = Instance.Pivot is { Length: >= 2 } v ? v : [0, 0];
      return new Point(px.X - (int)Math.Round(pivot[0] * Instance.Width), px.Y - (int)Math.Round(pivot[1] * Instance.Height));
    }
  }

  /// <inheritdoc />
  public IEnumerable<Field> Fields
    => _fields ??= (Instance.FieldInstances ?? []).Where(x => x != null).Select(x => FieldReader.Read(_project, x)).ToArray();

  /// <inheritdoc />
  public Field? GetField(string identifier)
    => Fields.FirstOrDefault(x => x.Identifier == identifier);

  /// <inheritdoc />
  public IReadOnlyList<string> Tags => Instance.Tags ?? [];

  /// <inheritdoc />
  public bool HasTag(string tag)
    => Tags.Contains(tag);

  /// <inheritdoc />
  public Point GridPosition
    => Instance.Grid is { Length: >= 2 } grid ? new Point((int)grid[0], (int)grid[1]) : Point.Zero;

  /// <inheritdoc />
  public Color Color
    => string.IsNullOrEmpty(Instance.SmartColor) ? Color.White : Instance.SmartColor.FromRGBAHex();

  /// <inheritdoc />
  ILDtkLayerInstance ILDtkEntityInstance.Layer => Layer;

  /// <summary>
  /// Constructor to wrap an entity
  /// </summary>
  /// <param name="project">The project the entity belongs to</param>
  /// <param name="layer">The layer the entity is on</param>
  /// <param name="instance">The entity as read from the file</param>
  public LDtkEntityInstance(LDtkProject project, LDtkLayerInstance layer, EntityInstance instance)
  {
    _project = project;
    Instance = instance ?? throw new ArgumentNullException(nameof(instance), "EntityInstance cannot be null.");
    Layer = layer;
  }
}
