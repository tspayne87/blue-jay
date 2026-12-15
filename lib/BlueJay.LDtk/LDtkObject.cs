using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlueJay.LDtk;

// The parts of an LDtk project (https://ldtk.io/json) a game reads: what it takes to draw the tiles, plus the data
// game code uses (levels, layers, entities, fields, IntGrid values, tile and enum tags). Editor-only data is left out
// and skipped while reading: auto-layer rules, field definitions, editor settings, the table of contents, export
// options and cached pixel data. Reading fewer types also means less code to compile the first time a project loads.
// Property names follow the LDtk JSON; values LDtk computes for the export start with two underscores there.

/// <summary>
/// An LDtk project file
/// </summary>
public class LDtkObject
{
  /// <summary>
  /// The project's unique id
  /// </summary>
  [JsonPropertyName("iid")]
  public string Iid { get; set; } = string.Empty;

  /// <summary>
  /// The LDtk version that saved the file
  /// </summary>
  [JsonPropertyName("jsonVersion")]
  public string? JsonVersion { get; set; }

  /// <summary>
  /// The definitions of layers, entities, enums and tilesets
  /// </summary>
  [JsonPropertyName("defs")]
  public Definitions Defs { get; set; } = new Definitions();

  /// <summary>
  /// The levels, for a project that does not use multiple worlds
  /// </summary>
  [JsonPropertyName("levels")]
  public Level[] Levels { get; set; } = [];

  /// <summary>
  /// The worlds, for a project that uses multiple worlds
  /// </summary>
  [JsonPropertyName("worlds")]
  public World[] Worlds { get; set; } = [];

  /// <summary>
  /// If each level is saved in its own file
  /// </summary>
  [JsonPropertyName("externalLevels")]
  public bool ExternalLevels { get; set; }

  /// <summary>
  /// How the levels are laid out, for a project that does not use multiple worlds
  /// </summary>
  [JsonPropertyName("worldLayout")]
  public WorldLayout? WorldLayout { get; set; }

  /// <summary>
  /// The width of a cell of the GridVania layout, for a project that does not use multiple worlds
  /// </summary>
  [JsonPropertyName("worldGridWidth")]
  public long? WorldGridWidth { get; set; }

  /// <summary>
  /// The height of a cell of the GridVania layout, for a project that does not use multiple worlds
  /// </summary>
  [JsonPropertyName("worldGridHeight")]
  public long? WorldGridHeight { get; set; }
}

/// <summary>
/// The definitions of a project
/// </summary>
public class Definitions
{
  /// <summary>
  /// The entity definitions
  /// </summary>
  [JsonPropertyName("entities")]
  public EntityDefinition[] Entities { get; set; } = [];

  /// <summary>
  /// The enums defined in the project
  /// </summary>
  [JsonPropertyName("enums")]
  public EnumDefinition[] Enums { get; set; } = [];

  /// <summary>
  /// The enums read from other files
  /// </summary>
  [JsonPropertyName("externalEnums")]
  public EnumDefinition[] ExternalEnums { get; set; } = [];

  /// <summary>
  /// The layer definitions
  /// </summary>
  [JsonPropertyName("layers")]
  public LayerDefinition[] Layers { get; set; } = [];

  /// <summary>
  /// The tileset definitions
  /// </summary>
  [JsonPropertyName("tilesets")]
  public TilesetDefinition[] Tilesets { get; set; } = [];
}

/// <summary>
/// An entity definition
/// </summary>
public class EntityDefinition
{
  /// <summary>
  /// The name of the entity
  /// </summary>
  [JsonPropertyName("identifier")]
  public string Identifier { get; set; } = string.Empty;

  /// <summary>
  /// The definition's unique id
  /// </summary>
  [JsonPropertyName("uid")]
  public long Uid { get; set; }

  /// <summary>
  /// The tags given to the entity
  /// </summary>
  [JsonPropertyName("tags")]
  public string[] Tags { get; set; } = [];

  /// <summary>
  /// The default width, in pixels
  /// </summary>
  [JsonPropertyName("width")]
  public long Width { get; set; }

  /// <summary>
  /// The default height, in pixels
  /// </summary>
  [JsonPropertyName("height")]
  public long Height { get; set; }

  /// <summary>
  /// The entity's color, as a hex string
  /// </summary>
  [JsonPropertyName("color")]
  public string? Color { get; set; }

  /// <summary>
  /// The pivot across, from 0 to 1
  /// </summary>
  [JsonPropertyName("pivotX")]
  public double PivotX { get; set; }

  /// <summary>
  /// The pivot down, from 0 to 1
  /// </summary>
  [JsonPropertyName("pivotY")]
  public double PivotY { get; set; }

  /// <summary>
  /// The tile shown for the entity, if any
  /// </summary>
  [JsonPropertyName("tileRect")]
  public TilesetRectangle? TileRect { get; set; }

  /// <summary>
  /// How the tile is fitted to the entity
  /// </summary>
  [JsonPropertyName("tileRenderMode")]
  public TileRenderMode TileRenderMode { get; set; }

  /// <summary>
  /// The borders of the tile for <see cref="TileRenderMode.NineSlice"/>: top, right, bottom, left
  /// </summary>
  [JsonPropertyName("nineSliceBorders")]
  public long[] NineSliceBorders { get; set; } = [];
}

/// <summary>
/// A rectangle of a tileset
/// </summary>
public class TilesetRectangle
{
  /// <summary>
  /// The tileset's unique id
  /// </summary>
  [JsonPropertyName("tilesetUid")]
  public long TilesetUid { get; set; }

  /// <summary>
  /// Left, in pixels
  /// </summary>
  [JsonPropertyName("x")]
  public long X { get; set; }

  /// <summary>
  /// Top, in pixels
  /// </summary>
  [JsonPropertyName("y")]
  public long Y { get; set; }

  /// <summary>
  /// Width, in pixels
  /// </summary>
  [JsonPropertyName("w")]
  public long W { get; set; }

  /// <summary>
  /// Height, in pixels
  /// </summary>
  [JsonPropertyName("h")]
  public long H { get; set; }
}

/// <summary>
/// An enum definition
/// </summary>
public class EnumDefinition
{
  /// <summary>
  /// The name of the enum
  /// </summary>
  [JsonPropertyName("identifier")]
  public string Identifier { get; set; } = string.Empty;

  /// <summary>
  /// The definition's unique id
  /// </summary>
  [JsonPropertyName("uid")]
  public long Uid { get; set; }

  /// <summary>
  /// The values of the enum
  /// </summary>
  [JsonPropertyName("values")]
  public EnumValueDefinition[] Values { get; set; } = [];

  /// <summary>
  /// The tags given to the enum
  /// </summary>
  [JsonPropertyName("tags")]
  public string[] Tags { get; set; } = [];

  /// <summary>
  /// The file the enum was read from, for an external enum
  /// </summary>
  [JsonPropertyName("externalRelPath")]
  public string? ExternalRelPath { get; set; }

  /// <summary>
  /// The tileset the value icons come from
  /// </summary>
  [JsonPropertyName("iconTilesetUid")]
  public long? IconTilesetUid { get; set; }
}

/// <summary>
/// A value of an enum
/// </summary>
public class EnumValueDefinition
{
  /// <summary>
  /// The name of the value
  /// </summary>
  [JsonPropertyName("id")]
  public string Id { get; set; } = string.Empty;

  /// <summary>
  /// The value's color, as a number
  /// </summary>
  [JsonPropertyName("color")]
  public long Color { get; set; }

  /// <summary>
  /// The value's icon, if any
  /// </summary>
  [JsonPropertyName("tileRect")]
  public TilesetRectangle? TileRect { get; set; }
}

/// <summary>
/// A layer definition
/// </summary>
public class LayerDefinition
{
  /// <summary>
  /// The name of the layer
  /// </summary>
  [JsonPropertyName("identifier")]
  public string Identifier { get; set; } = string.Empty;

  /// <summary>
  /// The definition's unique id
  /// </summary>
  [JsonPropertyName("uid")]
  public long Uid { get; set; }

  /// <summary>
  /// The kind of layer: IntGrid, Entities, Tiles or AutoLayer
  /// </summary>
  [JsonPropertyName("__type")]
  public string Type { get; set; } = string.Empty;

  /// <summary>
  /// The size of a grid cell, in pixels
  /// </summary>
  [JsonPropertyName("gridSize")]
  public long GridSize { get; set; }

  /// <summary>
  /// The tileset of the layer, if any
  /// </summary>
  [JsonPropertyName("tilesetDefUid")]
  public long? TilesetDefUid { get; set; }

  /// <summary>
  /// The values of an IntGrid layer
  /// </summary>
  [JsonPropertyName("intGridValues")]
  public IntGridValueDefinition[] IntGridValues { get; set; } = [];

  /// <summary>
  /// The groups the IntGrid values are sorted into
  /// </summary>
  [JsonPropertyName("intGridValuesGroups")]
  public IntGridValueGroupDefinition[] IntGridValuesGroups { get; set; } = [];

  /// <summary>
  /// How much the layer moves with the camera across, from -1 to 1; 0 moves with the level
  /// </summary>
  [JsonPropertyName("parallaxFactorX")]
  public double ParallaxFactorX { get; set; }

  /// <summary>
  /// How much the layer moves with the camera down, from -1 to 1; 0 moves with the level
  /// </summary>
  [JsonPropertyName("parallaxFactorY")]
  public double ParallaxFactorY { get; set; }

  /// <summary>
  /// If the layer is scaled by its parallax factor
  /// </summary>
  [JsonPropertyName("parallaxScaling")]
  public bool ParallaxScaling { get; set; }
}

/// <summary>
/// A value of an IntGrid layer
/// </summary>
public class IntGridValueDefinition
{
  /// <summary>
  /// The number stored in the grid
  /// </summary>
  [JsonPropertyName("value")]
  public long Value { get; set; }

  /// <summary>
  /// The name of the value, if it has one
  /// </summary>
  [JsonPropertyName("identifier")]
  public string? Identifier { get; set; }

  /// <summary>
  /// The value's color, as a hex string
  /// </summary>
  [JsonPropertyName("color")]
  public string? Color { get; set; }

  /// <summary>
  /// The value's tile, if any
  /// </summary>
  [JsonPropertyName("tile")]
  public TilesetRectangle? Tile { get; set; }

  /// <summary>
  /// The group the value is in, 0 for none
  /// </summary>
  [JsonPropertyName("groupUid")]
  public long GroupUid { get; set; }
}

/// <summary>
/// A group of IntGrid values
/// </summary>
public class IntGridValueGroupDefinition
{
  /// <summary>
  /// The group's unique id
  /// </summary>
  [JsonPropertyName("uid")]
  public long Uid { get; set; }

  /// <summary>
  /// The name of the group, if it has one
  /// </summary>
  [JsonPropertyName("identifier")]
  public string? Identifier { get; set; }

  /// <summary>
  /// The group's color, as a hex string
  /// </summary>
  [JsonPropertyName("color")]
  public string? Color { get; set; }
}

/// <summary>
/// A tileset definition
/// </summary>
public class TilesetDefinition
{
  /// <summary>
  /// The name of the tileset
  /// </summary>
  [JsonPropertyName("identifier")]
  public string Identifier { get; set; } = string.Empty;

  /// <summary>
  /// The definition's unique id
  /// </summary>
  [JsonPropertyName("uid")]
  public long Uid { get; set; }

  /// <summary>
  /// The image, relative to the project file; null for an embedded atlas
  /// </summary>
  [JsonPropertyName("relPath")]
  public string? RelPath { get; set; }

  /// <summary>
  /// Set when the tileset is one of LDtk's own atlases instead of an image
  /// </summary>
  [JsonPropertyName("embedAtlas")]
  public EmbedAtlas? EmbedAtlas { get; set; }

  /// <summary>
  /// The image's width, in pixels
  /// </summary>
  [JsonPropertyName("pxWid")]
  public long PxWid { get; set; }

  /// <summary>
  /// The image's height, in pixels
  /// </summary>
  [JsonPropertyName("pxHei")]
  public long PxHei { get; set; }

  /// <summary>
  /// The size of a tile, in pixels
  /// </summary>
  [JsonPropertyName("tileGridSize")]
  public long TileGridSize { get; set; }

  /// <summary>
  /// The space between tiles, in pixels
  /// </summary>
  [JsonPropertyName("spacing")]
  public long Spacing { get; set; }

  /// <summary>
  /// The space around the tiles, in pixels
  /// </summary>
  [JsonPropertyName("padding")]
  public long Padding { get; set; }

  /// <summary>
  /// The number of tiles across
  /// </summary>
  [JsonPropertyName("__cWid")]
  public long CWid { get; set; }

  /// <summary>
  /// The number of tiles down
  /// </summary>
  [JsonPropertyName("__cHei")]
  public long CHei { get; set; }

  /// <summary>
  /// The tags given to the tileset
  /// </summary>
  [JsonPropertyName("tags")]
  public string[] Tags { get; set; } = [];

  /// <summary>
  /// The enum whose values tag the tiles, if any
  /// </summary>
  [JsonPropertyName("tagsSourceEnumUid")]
  public long? TagsSourceEnumUid { get; set; }

  /// <summary>
  /// The tiles tagged with each enum value
  /// </summary>
  [JsonPropertyName("enumTags")]
  public EnumTagValue[] EnumTags { get; set; } = [];

  /// <summary>
  /// The text given to single tiles
  /// </summary>
  [JsonPropertyName("customData")]
  public TileCustomMetadata[] CustomData { get; set; } = [];
}

/// <summary>
/// The text given to a tile
/// </summary>
public class TileCustomMetadata
{
  /// <summary>
  /// The tile's id
  /// </summary>
  [JsonPropertyName("tileId")]
  public long TileId { get; set; }

  /// <summary>
  /// The text
  /// </summary>
  [JsonPropertyName("data")]
  public string Data { get; set; } = string.Empty;
}

/// <summary>
/// The tiles tagged with an enum value
/// </summary>
public class EnumTagValue
{
  /// <summary>
  /// The enum value
  /// </summary>
  [JsonPropertyName("enumValueId")]
  public string EnumValueId { get; set; } = string.Empty;

  /// <summary>
  /// The ids of the tagged tiles
  /// </summary>
  [JsonPropertyName("tileIds")]
  public long[] TileIds { get; set; } = [];
}

/// <summary>
/// A world of a project that uses multiple worlds
/// </summary>
public class World
{
  /// <summary>
  /// The world's unique id
  /// </summary>
  [JsonPropertyName("iid")]
  public string Iid { get; set; } = string.Empty;

  /// <summary>
  /// The name of the world
  /// </summary>
  [JsonPropertyName("identifier")]
  public string Identifier { get; set; } = string.Empty;

  /// <summary>
  /// The levels of the world
  /// </summary>
  [JsonPropertyName("levels")]
  public Level[] Levels { get; set; } = [];

  /// <summary>
  /// How the levels are laid out
  /// </summary>
  [JsonPropertyName("worldLayout")]
  public WorldLayout? WorldLayout { get; set; }

  /// <summary>
  /// The width of a cell of the GridVania layout
  /// </summary>
  [JsonPropertyName("worldGridWidth")]
  public long WorldGridWidth { get; set; }

  /// <summary>
  /// The height of a cell of the GridVania layout
  /// </summary>
  [JsonPropertyName("worldGridHeight")]
  public long WorldGridHeight { get; set; }
}

/// <summary>
/// A level
/// </summary>
public class Level
{
  /// <summary>
  /// The level's unique id
  /// </summary>
  [JsonPropertyName("iid")]
  public string Iid { get; set; } = string.Empty;

  /// <summary>
  /// The level's unique number id
  /// </summary>
  [JsonPropertyName("uid")]
  public long Uid { get; set; }

  /// <summary>
  /// The name of the level
  /// </summary>
  [JsonPropertyName("identifier")]
  public string Identifier { get; set; } = string.Empty;

  /// <summary>
  /// Left of the level in its world, in pixels
  /// </summary>
  [JsonPropertyName("worldX")]
  public long WorldX { get; set; }

  /// <summary>
  /// Top of the level in its world, in pixels
  /// </summary>
  [JsonPropertyName("worldY")]
  public long WorldY { get; set; }

  /// <summary>
  /// The depth of the level, for levels stacked on top of each other
  /// </summary>
  [JsonPropertyName("worldDepth")]
  public long WorldDepth { get; set; }

  /// <summary>
  /// The width of the level, in pixels
  /// </summary>
  [JsonPropertyName("pxWid")]
  public long PxWid { get; set; }

  /// <summary>
  /// The height of the level, in pixels
  /// </summary>
  [JsonPropertyName("pxHei")]
  public long PxHei { get; set; }

  /// <summary>
  /// The background color, as a hex string: the level's own or the project's default
  /// </summary>
  [JsonPropertyName("__bgColor")]
  public string? BgColor { get; set; }

  /// <summary>
  /// The background image, relative to the project file, if any
  /// </summary>
  [JsonPropertyName("bgRelPath")]
  public string? BgRelPath { get; set; }

  /// <summary>
  /// Where and how big the background image is drawn, if the level has one
  /// </summary>
  [JsonPropertyName("__bgPos")]
  public LevelBackgroundPosition? BgPos { get; set; }

  /// <summary>
  /// The levels next to this one
  /// </summary>
  [JsonPropertyName("__neighbours")]
  public NeighbourLevel[] Neighbours { get; set; } = [];

  /// <summary>
  /// The file the level is saved in, when each level is saved in its own file
  /// </summary>
  [JsonPropertyName("externalRelPath")]
  public string? ExternalRelPath { get; set; }

  /// <summary>
  /// The level's own fields
  /// </summary>
  [JsonPropertyName("fieldInstances")]
  public FieldInstance[] FieldInstances { get; set; } = [];

  /// <summary>
  /// The layers, top first; null when the level is saved in its own file
  /// </summary>
  [JsonPropertyName("layerInstances")]
  public LayerInstance[]? LayerInstances { get; set; }
}

/// <summary>
/// Where and how big a level's background image is drawn
/// </summary>
public class LevelBackgroundPosition
{
  /// <summary>
  /// The part of the image used: left, top, width and height, in pixels
  /// </summary>
  [JsonPropertyName("cropRect")]
  public double[] CropRect { get; set; } = [];

  /// <summary>
  /// The scale across and down
  /// </summary>
  [JsonPropertyName("scale")]
  public double[] Scale { get; set; } = [];

  /// <summary>
  /// Where the image's top left corner is in the level, in pixels
  /// </summary>
  [JsonPropertyName("topLeftPx")]
  public long[] TopLeftPx { get; set; } = [];
}

/// <summary>
/// A level next to another
/// </summary>
public class NeighbourLevel
{
  /// <summary>
  /// The side it is on: n, s, e, w, ne, nw, se, sw, &lt; (below), &gt; (above) or o (overlapping)
  /// </summary>
  [JsonPropertyName("dir")]
  public string Dir { get; set; } = string.Empty;

  /// <summary>
  /// The neighbour's unique id
  /// </summary>
  [JsonPropertyName("levelIid")]
  public string LevelIid { get; set; } = string.Empty;
}

/// <summary>
/// A layer of a level
/// </summary>
public class LayerInstance
{
  /// <summary>
  /// The layer's unique id
  /// </summary>
  [JsonPropertyName("iid")]
  public string Iid { get; set; } = string.Empty;

  /// <summary>
  /// The name of the layer
  /// </summary>
  [JsonPropertyName("__identifier")]
  public string Identifier { get; set; } = string.Empty;

  /// <summary>
  /// The kind of layer: IntGrid, Entities, Tiles or AutoLayer
  /// </summary>
  [JsonPropertyName("__type")]
  public string Type { get; set; } = string.Empty;

  /// <summary>
  /// The layer definition's unique id
  /// </summary>
  [JsonPropertyName("layerDefUid")]
  public long LayerDefUid { get; set; }

  /// <summary>
  /// The level's unique number id
  /// </summary>
  [JsonPropertyName("levelId")]
  public long LevelId { get; set; }

  /// <summary>
  /// The number of cells across
  /// </summary>
  [JsonPropertyName("__cWid")]
  public long CWid { get; set; }

  /// <summary>
  /// The number of cells down
  /// </summary>
  [JsonPropertyName("__cHei")]
  public long CHei { get; set; }

  /// <summary>
  /// The size of a cell, in pixels
  /// </summary>
  [JsonPropertyName("__gridSize")]
  public long GridSize { get; set; }

  /// <summary>
  /// The layer's opacity, from 0 to 1
  /// </summary>
  [JsonPropertyName("__opacity")]
  public double Opacity { get; set; } = 1;

  /// <summary>
  /// How far the layer is moved across, in pixels: its definition's offset and its own
  /// </summary>
  [JsonPropertyName("__pxTotalOffsetX")]
  public long PxTotalOffsetX { get; set; }

  /// <summary>
  /// How far the layer is moved down, in pixels: its definition's offset and its own
  /// </summary>
  [JsonPropertyName("__pxTotalOffsetY")]
  public long PxTotalOffsetY { get; set; }

  /// <summary>
  /// The tileset used, if any
  /// </summary>
  [JsonPropertyName("__tilesetDefUid")]
  public long? TilesetDefUid { get; set; }

  /// <summary>
  /// The tileset's image, relative to the project file, if any
  /// </summary>
  [JsonPropertyName("__tilesetRelPath")]
  public string? TilesetRelPath { get; set; }

  /// <summary>
  /// If the layer is shown
  /// </summary>
  [JsonPropertyName("visible")]
  public bool Visible { get; set; } = true;

  /// <summary>
  /// The values of an IntGrid layer, row by row; 0 is empty
  /// </summary>
  [JsonPropertyName("intGridCsv")]
  public int[] IntGridCsv { get; set; } = [];

  /// <summary>
  /// The tiles of an auto layer, or of an IntGrid layer with auto rules
  /// </summary>
  [JsonPropertyName("autoLayerTiles")]
  public TileInstance[] AutoLayerTiles { get; set; } = [];

  /// <summary>
  /// The tiles of a tile layer
  /// </summary>
  [JsonPropertyName("gridTiles")]
  public TileInstance[] GridTiles { get; set; } = [];

  /// <summary>
  /// The entities of an entity layer
  /// </summary>
  [JsonPropertyName("entityInstances")]
  public EntityInstance[] EntityInstances { get; set; } = [];
}

/// <summary>
/// A tile of a layer as saved
/// </summary>
public class TileInstance
{
  /// <summary>
  /// Where the tile is in the layer, in pixels
  /// </summary>
  [JsonPropertyName("px")]
  public long[] Px { get; set; } = [];

  /// <summary>
  /// Where the tile is in the tileset, in pixels
  /// </summary>
  [JsonPropertyName("src")]
  public long[] Src { get; set; } = [];

  /// <summary>
  /// How the tile is flipped: 1 across, 2 down
  /// </summary>
  [JsonPropertyName("f")]
  public long F { get; set; }

  /// <summary>
  /// The tile's id in its tileset
  /// </summary>
  [JsonPropertyName("t")]
  public long T { get; set; }

  /// <summary>
  /// The tile's opacity, from 0 to 1
  /// </summary>
  [JsonPropertyName("a")]
  public double A { get; set; } = 1;
}

/// <summary>
/// An entity placed in a level
/// </summary>
public class EntityInstance
{
  /// <summary>
  /// The entity's unique id
  /// </summary>
  [JsonPropertyName("iid")]
  public string Iid { get; set; } = string.Empty;

  /// <summary>
  /// The name of the entity's definition
  /// </summary>
  [JsonPropertyName("__identifier")]
  public string Identifier { get; set; } = string.Empty;

  /// <summary>
  /// The entity definition's unique id
  /// </summary>
  [JsonPropertyName("defUid")]
  public long DefUid { get; set; }

  /// <summary>
  /// The tags of the entity's definition
  /// </summary>
  [JsonPropertyName("__tags")]
  public string[] Tags { get; set; } = [];

  /// <summary>
  /// Where the pivot is in the level, in pixels
  /// </summary>
  [JsonPropertyName("px")]
  public long[] Px { get; set; } = [];

  /// <summary>
  /// The cell the pivot is in
  /// </summary>
  [JsonPropertyName("__grid")]
  public long[] Grid { get; set; } = [];

  /// <summary>
  /// The pivot, from 0 to 1 across and down
  /// </summary>
  [JsonPropertyName("__pivot")]
  public double[] Pivot { get; set; } = [];

  /// <summary>
  /// Where the pivot is in the world, in pixels; null for a world laid out in a line
  /// </summary>
  [JsonPropertyName("__worldX")]
  public long? WorldX { get; set; }

  /// <summary>
  /// Where the pivot is in the world, in pixels; null for a world laid out in a line
  /// </summary>
  [JsonPropertyName("__worldY")]
  public long? WorldY { get; set; }

  /// <summary>
  /// The width, in pixels
  /// </summary>
  [JsonPropertyName("width")]
  public long Width { get; set; }

  /// <summary>
  /// The height, in pixels
  /// </summary>
  [JsonPropertyName("height")]
  public long Height { get; set; }

  /// <summary>
  /// The color LDtk shows the entity in, as a hex string
  /// </summary>
  [JsonPropertyName("__smartColor")]
  public string? SmartColor { get; set; }

  /// <summary>
  /// The tile LDtk shows for the entity, if any
  /// </summary>
  [JsonPropertyName("__tile")]
  public TilesetRectangle? Tile { get; set; }

  /// <summary>
  /// The entity's fields
  /// </summary>
  [JsonPropertyName("fieldInstances")]
  public FieldInstance[] FieldInstances { get; set; } = [];
}

/// <summary>
/// A field of an entity or level
/// </summary>
public class FieldInstance
{
  /// <summary>
  /// The name of the field
  /// </summary>
  [JsonPropertyName("__identifier")]
  public string Identifier { get; set; } = string.Empty;

  /// <summary>
  /// The type of the field, such as Int, LocalEnum.Doors or Array&lt;Point&gt;
  /// </summary>
  [JsonPropertyName("__type")]
  public string Type { get; set; } = string.Empty;

  /// <summary>
  /// The value as saved
  /// </summary>
  [JsonPropertyName("__value")]
  public JsonElement Value { get; set; }

  /// <summary>
  /// The field definition's unique id
  /// </summary>
  [JsonPropertyName("defUid")]
  public long DefUid { get; set; }
}

/// <summary>
/// A reference to an entity, as saved in an EntityRef field
/// </summary>
public class ReferenceToAnEntityInstance
{
  /// <summary>
  /// The entity's unique id
  /// </summary>
  [JsonPropertyName("entityIid")]
  public string EntityIid { get; set; } = string.Empty;

  /// <summary>
  /// The unique id of the entity's layer
  /// </summary>
  [JsonPropertyName("layerIid")]
  public string LayerIid { get; set; } = string.Empty;

  /// <summary>
  /// The unique id of the entity's level
  /// </summary>
  [JsonPropertyName("levelIid")]
  public string LevelIid { get; set; } = string.Empty;

  /// <summary>
  /// The unique id of the entity's world
  /// </summary>
  [JsonPropertyName("worldIid")]
  public string WorldIid { get; set; } = string.Empty;
}

/// <summary>
/// A grid cell, as saved in a Point field
/// </summary>
public class GridPoint
{
  /// <summary>
  /// The column
  /// </summary>
  [JsonPropertyName("cx")]
  public long Cx { get; set; }

  /// <summary>
  /// The row
  /// </summary>
  [JsonPropertyName("cy")]
  public long Cy { get; set; }
}

/// <summary>
/// How the levels of a world are laid out
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<WorldLayout>))]
public enum WorldLayout { Free, GridVania, LinearHorizontal, LinearVertical }

/// <summary>
/// How an entity's tile is fitted to the entity
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<TileRenderMode>))]
public enum TileRenderMode { Cover, FitInside, FullSizeCropped, FullSizeUncropped, NineSlice, Repeat, Stretch }

/// <summary>
/// LDtk's own atlases a tileset can use instead of an image
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<EmbedAtlas>))]
public enum EmbedAtlas { LdtkIcons }

/// <summary>
/// The serializer options LDtk files are read with
/// </summary>
internal static class Converter
{
  /// <summary>
  /// The options: property names come from the model's attributes, anything else in the file is skipped
  /// </summary>
  public static readonly JsonSerializerOptions Settings = new(JsonSerializerDefaults.General);
}
