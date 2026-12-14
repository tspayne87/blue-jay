using BlueJay.Core.Container;
using Microsoft.Xna.Framework;

namespace BlueJay.LDtk.Data;

/// <summary>
/// A tile of a tileset: the tileset's texture and where the tile is in it
/// </summary>
public sealed class LDtkTile
{
  /// <summary>
  /// The texture of the tileset
  /// </summary>
  public ITexture2DContainer Texture { get; }

  /// <summary>
  /// Where the tile is in the tileset, in pixels
  /// </summary>
  public Rectangle SourceRectangle { get; }

  /// <summary>
  /// Constructor to build out a tile
  /// </summary>
  /// <param name="texture">The texture of the tileset</param>
  /// <param name="sourceRectangle">Where the tile is in the tileset</param>
  public LDtkTile(ITexture2DContainer texture, Rectangle sourceRectangle)
  {
    Texture = texture ?? throw new ArgumentNullException(nameof(texture));
    SourceRectangle = sourceRectangle;
  }
}
