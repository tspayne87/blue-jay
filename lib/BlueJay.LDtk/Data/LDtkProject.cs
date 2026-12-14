using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using BlueJay.Utils;

namespace BlueJay.LDtk.Data;

/// <summary>
/// A loaded LDtk project: the worlds, levels, layers and entities wrapped once, and the lookups that field values need
/// (tilesets, enums and entities by IID)
/// </summary>
internal sealed class LDtkProject
{
  /// <summary>
  /// The project as read from the file
  /// </summary>
  public LDtkObject Root { get; }

  /// <summary>
  /// The content manager textures are loaded through
  /// </summary>
  public IContentManagerContainer Content { get; }

  /// <summary>
  /// The graphics device, used to bake tile layers into textures
  /// </summary>
  public IGraphicsDeviceContainer Graphics { get; }

  /// <summary>
  /// The sprite batch, used to bake tile layers into textures
  /// </summary>
  public ISpriteBatchContainer SpriteBatch { get; }

  /// <summary>
  /// The worlds of the project. A project that does not use multiple worlds keeps its levels on the root, and is given
  /// one world holding them
  /// </summary>
  public IReadOnlyList<LDtkWorld> Worlds { get; }

  /// <summary>
  /// The folder of the project's asset, paths in the project are relative to it
  /// </summary>
  private readonly string _folder;

  /// <summary>
  /// Tileset definitions by UID
  /// </summary>
  private readonly Dictionary<long, TilesetDefinition> _tilesets;

  /// <summary>
  /// Enum definitions by identifier
  /// </summary>
  private readonly Dictionary<string, EnumDefinition> _enums;

  /// <summary>
  /// Every entity of the project by IID, for entity references
  /// </summary>
  private readonly Dictionary<string, LDtkEntityInstance> _entities = new Dictionary<string, LDtkEntityInstance>();

  /// <summary>
  /// Constructor to wrap a loaded project
  /// </summary>
  /// <param name="root">The project as read from the file</param>
  /// <param name="assetName">The asset name the project was loaded from, paths in it are relative to its folder</param>
  /// <param name="content">The content manager textures are loaded through</param>
  /// <param name="graphics">The graphics device, used to bake tile layers into textures</param>
  /// <param name="spriteBatch">The sprite batch, used to bake tile layers into textures</param>
  public LDtkProject(LDtkObject root, string assetName, IContentManagerContainer content, IGraphicsDeviceContainer graphics, ISpriteBatchContainer spriteBatch)
  {
    Root = root ?? throw new ArgumentNullException(nameof(root));
    Content = content;
    Graphics = graphics;
    SpriteBatch = spriteBatch;
    _folder = Path.GetDirectoryName(assetName.Replace('\\', '/'))?.Replace('\\', '/') ?? string.Empty;

    _tilesets = (root.Defs?.Tilesets ?? []).ToDictionary(x => x.Uid);
    _enums = (root.Defs?.Enums ?? []).ToDictionary(x => x.Identifier);

    var worlds = root.Worlds is { Length: > 0 }
      ? root.Worlds
      : [new World() { Iid = root.Iid, Identifier = "World", Levels = root.Levels ?? [] }];
    Worlds = worlds.Where(x => x != null).Select(x => new LDtkWorld(this, x)).ToArray();
  }

  /// <summary>
  /// Records an entity so entity references can find it
  /// </summary>
  public void Register(LDtkEntityInstance entity)
    => _entities[entity.Iid] = entity;

  /// <summary>
  /// Finds an entity by its IID
  /// </summary>
  public LDtkEntityInstance? FindEntity(string? iid)
    => iid != null && _entities.TryGetValue(iid, out var entity) ? entity : null;

  /// <summary>
  /// Finds a tileset definition by its UID
  /// </summary>
  public TilesetDefinition GetTileset(long uid)
    => _tilesets.TryGetValue(uid, out var tileset)
      ? tileset
      : throw new InvalidOperationException($"Tileset with UID {uid} not found in LDtk definitions.");

  /// <summary>
  /// Finds an enum definition by its identifier
  /// </summary>
  public EnumDefinition GetEnum(string identifier)
    => _enums.TryGetValue(identifier, out var definition)
      ? definition
      : throw new InvalidOperationException($"Enum '{identifier}' not found in LDtk definitions.");

  /// <summary>
  /// Loads the texture of a tileset
  /// </summary>
  public ITexture2DContainer LoadTileset(TilesetDefinition tileset)
    => Content.Load<ITexture2DContainer>(AssetName(tileset.RelPath));

  /// <summary>
  /// Turns a path relative to the project file into a content asset name: relative to the content folder, without its
  /// extension, with <c>..</c> and <c>.</c> resolved
  /// </summary>
  /// <param name="relativePath">The path as LDtk saved it, such as <c>../tiles/dungeon.png</c></param>
  /// <returns>Will return the asset name, such as <c>tiles/dungeon</c></returns>
  public string AssetName(string relativePath)
  {
    if (string.IsNullOrEmpty(relativePath))
      throw new InvalidOperationException("The LDtk project has an empty asset path.");

    var path = Path.ChangeExtension(relativePath.Replace('\\', '/'), null);
    var parts = new List<string>();
    foreach (var part in (_folder.Length > 0 ? _folder + "/" + path : path).Split('/'))
    {
      if (part.Length == 0 || part == ".")
        continue;
      if (part == ".." && parts.Count > 0 && parts[^1] != "..")
        parts.RemoveAt(parts.Count - 1);
      else
        parts.Add(part);
    }
    return string.Join("/", parts);
  }
}
