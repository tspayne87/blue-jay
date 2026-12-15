using BlueJay.Core;
using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BlueJay.LDtk.Data;

/// <summary>
/// A layer of a level in a loaded LDtk project
/// </summary>
internal class LDtkLayerInstance : ILDtkLayerInstance
{
  /// <summary>
  /// The project the layer belongs to
  /// </summary>
  private readonly LDtkProject _project;

  /// <summary>
  /// The entities on this layer, empty for layers that are not entity layers
  /// </summary>
  private readonly LDtkEntityInstance[] _entities;

  /// <summary>
  /// The tiles of a tile or auto layer, sorted by grid row then column
  /// </summary>
  private readonly LDtkLayerTile[] _tiles;

  /// <summary>
  /// Where each grid row starts in <see cref="_tiles"/>, with one more entry for the end of the last row
  /// </summary>
  private readonly int[] _rowStarts;

  /// <summary>
  /// The layer as read from the file
  /// </summary>
  public LayerInstance Instance { get; }

  /// <summary>
  /// The level the layer is in
  /// </summary>
  public LDtkLevel Level { get; }

  /// <inheritdoc />
  public string Identifier => Instance.Identifier;

  /// <inheritdoc />
  public string Iid => Instance.Iid;

  /// <inheritdoc />
  public LayerType InstanceType { get; }

  /// <inheritdoc />
  ILDtkLevel ILDtkLayerInstance.Level => Level;

  /// <inheritdoc />
  public bool Visible => Instance.Visible;

  /// <inheritdoc />
  public Point Offset => new Point((int)Instance.PxTotalOffsetX, (int)Instance.PxTotalOffsetY);

  /// <inheritdoc />
  public int GridSize => (int)Instance.GridSize;

  /// <inheritdoc />
  public Point Size => new Point((int)(Instance.CWid * Instance.GridSize), (int)(Instance.CHei * Instance.GridSize));

  /// <inheritdoc />
  public IEnumerable<ILDtkEntityInstance> Entities => _entities;

  /// <inheritdoc />
  public IReadOnlyList<LDtkLayerTile> Tiles => _tiles;

  /// <summary>
  /// The entities on this layer
  /// </summary>
  internal IReadOnlyList<LDtkEntityInstance> EntityList => _entities;

  /// <summary>
  /// Constructor to wrap a layer and its entities
  /// </summary>
  /// <param name="project">The project the layer belongs to</param>
  /// <param name="level">The level the layer is in</param>
  /// <param name="instance">The layer as read from the file</param>
  public LDtkLayerInstance(LDtkProject project, LDtkLevel level, LayerInstance instance)
  {
    _project = project;
    Instance = instance ?? throw new ArgumentNullException(nameof(instance), "LayerInstance cannot be null.");
    Level = level;
    InstanceType = Enum.Parse<LayerType>(instance.Type, true);

    _entities = (instance.EntityInstances ?? []).Where(x => x != null).Select(x => new LDtkEntityInstance(project, this, x)).ToArray();
    foreach (var entity in _entities)
      project.Register(entity);

    (_tiles, _rowStarts) = ReadTiles();
  }

  /// <inheritdoc />
  public ILDtkTileset? Tileset => _project.FindTileset(Instance.TilesetDefUid);

  /// <inheritdoc />
  public IntGrid CreateIntGrid()
  {
    // The values are in IntGridCsv, the older IntGrid list is no longer saved by LDtk
    if (InstanceType != LayerType.IntGrid)
      throw new InvalidOperationException("This layer instance is not of type IntGrid.");
    if (Instance.IntGridCsv == null || Instance.IntGridCsv.Length != Instance.CWid * Instance.CHei)
      throw new InvalidOperationException("IntGrid values are not available for this layer instance.");
    var definition = _project.FindLayer(Instance.LayerDefUid);
    var groups = (definition?.IntGridValuesGroups ?? []).Where(x => x != null).ToDictionary(x => x.Uid, x => x.Identifier);
    var values = (definition?.IntGridValues ?? []).Where(x => x != null).Select(x => new LDtkIntGridValue((int)x.Value, x.Identifier,
      string.IsNullOrEmpty(x.Color) ? Color.White : x.Color.FromRGBAHex(), groups.TryGetValue(x.GroupUid, out var group) ? group : null));
    return new IntGrid(Instance.IntGridCsv, (int)Instance.CWid, (int)Instance.CHei, (int)Instance.GridSize, values);
  }

  /// <inheritdoc />
  public ITexture2DContainer LoadTileset()
  {
    if (string.IsNullOrEmpty(Instance.TilesetRelPath))
      throw new InvalidOperationException("This layer instance has no tileset.");
    return _project.Content.Load<ITexture2DContainer>(_project.AssetName(Instance.TilesetRelPath));
  }

  /// <inheritdoc />
  public void DrawTiles(ISpriteBatchContainer batch, ITexture2DContainer tileset, Vector2 position, float scale = 1f, Rectangle? view = null)
  {
    RequireTiles();
    if (_tiles.Length == 0)
      return;

    var size = GridSize;
    var opacity = (float)Instance.Opacity;
    if (view == null)
    {
      for (var i = 0; i < _tiles.Length; ++i)
        DrawTile(batch, tileset, position, scale, size, opacity, in _tiles[i]);
      return;
    }

    // The view in layer pixels; a tile is drawn when its square touches it
    var area = view.Value;
    var left = (area.Left - position.X) / scale;
    var top = (area.Top - position.Y) / scale;
    var right = (area.Right - position.X) / scale;
    var bottom = (area.Bottom - position.Y) / scale;
    if (right <= left || bottom <= top)
      return;

    // Tiles sit in the cell of their top left corner and reach at most one grid size past it, so the cells one before the
    // view are checked too
    var rows = _rowStarts.Length - 1;
    // Tiles past the grid's top and bottom edges are kept in its first and last rows, so the rows are clamped to the grid
    var firstRow = Math.Clamp((int)MathF.Floor(top / size) - 1, 0, rows - 1);
    var lastRow = Math.Clamp((int)MathF.Floor(bottom / size), 0, rows - 1);
    var firstColumn = (int)MathF.Floor(left / size) - 1;
    var lastColumn = (int)MathF.Floor(right / size);
    var columns = (int)Instance.CWid;

    for (var row = firstRow; row <= lastRow; ++row)
    {
      for (var i = _rowStarts[row]; i < _rowStarts[row + 1]; ++i)
      {
        ref readonly var tile = ref _tiles[i];
        var column = FloorDiv(tile.Position.X, size);
        if (column < firstColumn)
          continue;
        if (column > lastColumn)
        {
          // Sorted by column, except tiles past the grid's right edge, which share the last place
          if (column < columns)
            break;
          continue;
        }
        if (tile.Position.X + size <= left || tile.Position.X >= right || tile.Position.Y + size <= top || tile.Position.Y >= bottom)
          continue;
        DrawTile(batch, tileset, position, scale, size, opacity, in tile);
      }
    }
  }

  /// <summary>
  /// Draws one tile of the layer
  /// </summary>
  private static void DrawTile(ISpriteBatchContainer batch, ITexture2DContainer tileset, Vector2 position, float scale, int size, float opacity, in LDtkLayerTile tile)
  {
    var at = position + tile.Position.ToVector2() * scale;
    var source = new Rectangle(tile.Source.X, tile.Source.Y, size, size);
    batch.Draw(tileset, at, source, Color.White * (opacity * tile.Alpha), 0, Vector2.Zero, scale, tile.Flip, 0);
  }

  /// <inheritdoc />
  public ITexture2DContainer CreateTexture(ITexture2DContainer? tileMap = null)
  {
    RequireTiles();
    tileMap ??= LoadTileset();

    var graphics = _project.Graphics;
    var spriteBatch = _project.SpriteBatch;
    var renderTarget = graphics.CreateRenderTarget2D(Size.X, Size.Y);
    graphics.SetRenderTarget(renderTarget);
    spriteBatch.Begin(samplerState: SamplerState.PointClamp);
    DrawTiles(spriteBatch, tileMap, Vector2.Zero);
    spriteBatch.End();
    graphics.SetRenderTarget(null);

    return renderTarget.AsTexture2DContainer();
  }

  /// <summary>
  /// Throws when the layer is not a tile or auto layer
  /// </summary>
  private void RequireTiles()
  {
    if (InstanceType != LayerType.AutoLayer && InstanceType != LayerType.Tiles)
      throw new InvalidOperationException("This layer instance is not of type AutoLayer or Tiles.");
  }

  /// <summary>
  /// Reads the tiles of a tile or auto layer into small structs sorted by grid row then column, keeping LDtk's order for
  /// tiles in the same cell, and empties the tile lists of the instance so the file's tile objects can be collected
  /// </summary>
  /// <returns>Will return the tiles and where each row starts in them</returns>
  private (LDtkLayerTile[] Tiles, int[] RowStarts) ReadTiles()
  {
    if (InstanceType != LayerType.AutoLayer && InstanceType != LayerType.Tiles)
      return ([], [0]);

    var source = Instance.AutoLayerTiles is { Length: > 0 } ? Instance.AutoLayerTiles : Instance.GridTiles ?? [];
    var size = Math.Max(1, GridSize);
    var rows = Math.Max(1, (int)Instance.CHei);
    var columns = Math.Max(1, (int)Instance.CWid);

    var tiles = new LDtkLayerTile[source.Length];
    var keys = new long[source.Length];
    var count = 0;
    foreach (var tile in source)
    {
      if (tile?.Px == null || tile.Px.Length < 2 || tile.Src == null || tile.Src.Length < 2)
        continue;

      var item = new LDtkLayerTile(new Point((int)tile.Px[0], (int)tile.Px[1]), new Point((int)tile.Src[0], (int)tile.Src[1]),
        (int)tile.T, (float)tile.A, (SpriteEffects)(tile.F & 3));
      var row = Math.Clamp(FloorDiv(item.Position.Y, size), 0, rows - 1);
      var column = Math.Clamp(FloorDiv(item.Position.X, size) + 1, 0, columns + 1);

      // Row, then column, then the place in the file so the sort keeps LDtk's order within a cell
      keys[count] = ((long)row * (columns + 2) + column) * source.Length + count;
      tiles[count++] = item;
    }
    Array.Resize(ref tiles, count);
    Array.Resize(ref keys, count);
    Array.Sort(keys, tiles);

    var rowStarts = new int[rows + 1];
    var next = 0;
    for (var row = 0; row < rows; ++row)
    {
      rowStarts[row] = next;
      while (next < count && keys[next] / source.Length / (columns + 2) == row)
        ++next;
    }
    rowStarts[rows] = count;

    Instance.AutoLayerTiles = [];
    Instance.GridTiles = [];
    return (tiles, rowStarts);
  }

  /// <summary>
  /// Divides and rounds down, also for negative values
  /// </summary>
  private static int FloorDiv(int value, int size)
    => value >= 0 ? value / size : -((-value + size - 1) / size);
}
