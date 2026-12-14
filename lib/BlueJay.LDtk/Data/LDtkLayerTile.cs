using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BlueJay.LDtk.Data;

/// <summary>
/// A tile of a tile or auto layer, kept small: a layer can hold tens of thousands of them
/// </summary>
public readonly struct LDtkLayerTile
{
  private readonly byte _flip;

  /// <summary>
  /// Where the tile's top left corner is in the layer, in pixels
  /// </summary>
  public Point Position { get; }

  /// <summary>
  /// Where the tile's top left corner is in the tileset, in pixels. The tile is the layer's grid size square
  /// </summary>
  public Point Source { get; }

  /// <summary>
  /// The tile's id in its tileset
  /// </summary>
  public int TileId { get; }

  /// <summary>
  /// The tile's own opacity, from 0 to 1
  /// </summary>
  public float Alpha { get; }

  /// <summary>
  /// How the tile is flipped
  /// </summary>
  public SpriteEffects Flip => (SpriteEffects)_flip;

  /// <summary>
  /// Constructor to build out a tile
  /// </summary>
  /// <param name="position">Where the tile is in the layer, in pixels</param>
  /// <param name="source">Where the tile is in the tileset, in pixels</param>
  /// <param name="tileId">The tile's id in its tileset</param>
  /// <param name="alpha">The tile's own opacity</param>
  /// <param name="flip">How the tile is flipped</param>
  public LDtkLayerTile(Point position, Point source, int tileId, float alpha, SpriteEffects flip)
  {
    Position = position;
    Source = source;
    TileId = tileId;
    Alpha = alpha;
    _flip = (byte)flip;
  }
}
