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
  }

  /// <inheritdoc />
  public IntGrid CreateIntGrid()
  {
    // The values are in IntGridCsv, the older IntGrid list is no longer saved by LDtk
    if (InstanceType != LayerType.IntGrid)
      throw new InvalidOperationException("This layer instance is not of type IntGrid.");
    if (Instance.IntGridCsv == null || Instance.IntGridCsv.Length != Instance.CWid * Instance.CHei)
      throw new InvalidOperationException("IntGrid values are not available for this layer instance.");
    return new IntGrid(Instance.IntGridCsv, Instance.CWid, Instance.CHei, Instance.GridSize);
  }

  /// <inheritdoc />
  public ITexture2DContainer LoadTileset()
  {
    if (string.IsNullOrEmpty(Instance.TilesetRelPath))
      throw new InvalidOperationException("This layer instance has no tileset.");
    return _project.Content.Load<ITexture2DContainer>(_project.AssetName(Instance.TilesetRelPath));
  }

  /// <inheritdoc />
  public void DrawTiles(ISpriteBatchContainer batch, ITexture2DContainer tileset, Vector2 position, float scale = 1f)
  {
    var tiles = Tiles();
    var size = (int)Instance.GridSize;
    var opacity = (float)Instance.Opacity;

    foreach (var tile in tiles)
    {
      var at = position + new Vector2(tile.Px[0], tile.Px[1]) * scale;
      var source = new Rectangle((int)tile.Src[0], (int)tile.Src[1], size, size);
      batch.Draw(tileset, at, source, Color.White * (opacity * (float)tile.A), 0, Vector2.Zero, scale, (SpriteEffects)tile.F, 0);
    }
  }

  /// <inheritdoc />
  public ITexture2DContainer CreateTexture(ITexture2DContainer? tileMap = null)
  {
    Tiles();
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
  /// The tiles of a tile or auto layer
  /// </summary>
  private TileInstance[] Tiles()
  {
    if (InstanceType != LayerType.AutoLayer && InstanceType != LayerType.Tiles)
      throw new InvalidOperationException("This layer instance is not of type AutoLayer or Tiles.");

    var tiles = Instance.AutoLayerTiles;
    if (tiles == null || tiles.Length == 0)
      tiles = Instance.GridTiles;
    return tiles ?? [];
  }
}
