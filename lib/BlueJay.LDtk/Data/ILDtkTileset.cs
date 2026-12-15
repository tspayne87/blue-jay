using BlueJay.Core.Container;
using Microsoft.Xna.Framework;

namespace BlueJay.LDtk.Data;

/// <summary>
/// A tileset of an LDtk project, with the tags and text LDtk lets you give its tiles
/// </summary>
public interface ILDtkTileset
{
  /// <summary>
  /// The name of the tileset
  /// </summary>
  string Identifier { get; }

  /// <summary>
  /// The tileset's unique id
  /// </summary>
  long Uid { get; }

  /// <summary>
  /// The size of a tile, in pixels
  /// </summary>
  int TileSize { get; }

  /// <summary>
  /// The number of tiles across and down
  /// </summary>
  Point Cells { get; }

  /// <summary>
  /// The tags given to the tileset
  /// </summary>
  IReadOnlyList<string> Tags { get; }

  /// <summary>
  /// Where a tile is in the image, in pixels
  /// </summary>
  /// <param name="tileId">The tile's id, as in <see cref="LDtkLayerTile.TileId"/></param>
  Rectangle GetSourceRectangle(int tileId);

  /// <summary>
  /// The text given to a tile in LDtk, such as JSON for a game's own tile settings
  /// </summary>
  /// <param name="tileId">The tile's id</param>
  /// <returns>Will return the text, or null when the tile has none</returns>
  string? GetCustomData(int tileId);

  /// <summary>
  /// The enum values a tile is tagged with, such as Solid or Water
  /// </summary>
  /// <param name="tileId">The tile's id</param>
  IReadOnlyList<string> GetEnumTags(int tileId);

  /// <summary>
  /// If a tile is tagged with an enum value
  /// </summary>
  /// <param name="tileId">The tile's id</param>
  /// <param name="enumValue">The enum value, such as Solid</param>
  bool HasEnumTag(int tileId, string enumValue);

  /// <summary>
  /// Loads the tileset's image through the content manager
  /// </summary>
  ITexture2DContainer Load();
}
