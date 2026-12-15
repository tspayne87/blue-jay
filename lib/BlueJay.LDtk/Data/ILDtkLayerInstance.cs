using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using Microsoft.Xna.Framework;

namespace BlueJay.LDtk.Data;

/// <summary>
/// A layer of an LDtk level
/// </summary>
public interface ILDtkLayerInstance
{
  /// <summary>
  /// The identifier of the layer
  /// </summary>
  string Identifier { get; }

  /// <summary>
  /// The unique instance id of the layer
  /// </summary>
  string Iid { get; }

  /// <summary>
  /// The kind of layer
  /// </summary>
  LayerType InstanceType { get; }

  /// <summary>
  /// The level the layer is in
  /// </summary>
  ILDtkLevel Level { get; }

  /// <summary>
  /// If the layer is shown. A layer hidden in LDtk is still loaded, <see cref="Systems.LDtkRenderingSystem"/>
  /// does not draw it
  /// </summary>
  bool Visible { get; }

  /// <summary>
  /// How far the layer is moved inside its level, in pixels: the layer definition's offset and this layer's own
  /// </summary>
  Point Offset { get; }

  /// <summary>
  /// The size of a grid cell, in pixels
  /// </summary>
  int GridSize { get; }

  /// <summary>
  /// The width and height of the layer, in pixels
  /// </summary>
  Point Size { get; }

  /// <summary>
  /// The entities on the layer, empty for layers that are not entity layers
  /// </summary>
  IEnumerable<ILDtkEntityInstance> Entities { get; }

  /// <summary>
  /// The tiles of a tile or auto layer, empty for other layers. They are sorted by grid row then column, keeping LDtk's
  /// order within a cell, so tiles that overlap are drawn in the order LDtk draws them. The tiles are read once when the
  /// project is loaded; <c>Instance.GridTiles</c> and <c>Instance.AutoLayerTiles</c> are emptied then, to save memory
  /// </summary>
  IReadOnlyList<LDtkLayerTile> Tiles { get; }

  /// <summary>
  /// The tileset of a tile or auto layer, with its tile tags and data; null for a layer without one
  /// </summary>
  ILDtkTileset? Tileset { get; }

  /// <summary>
  /// Gets the values of an IntGrid layer, with the names and colors the layer gives them
  /// </summary>
  IntGrid CreateIntGrid();

  /// <summary>
  /// Loads the texture of the layer's tileset through the content manager
  /// </summary>
  /// <returns>Will return the tileset texture</returns>
  ITexture2DContainer LoadTileset();

  /// <summary>
  /// Draws the tiles of a tile or auto layer, each with the layer's opacity and its own. The sprite batch must already
  /// be begun; the layer's offset and its level's position are not added
  /// </summary>
  /// <param name="batch">The begun sprite batch</param>
  /// <param name="tileset">The texture of the layer's tileset</param>
  /// <param name="position">Where the layer's top left corner is drawn</param>
  /// <param name="scale">How many drawn pixels each layer pixel takes</param>
  /// <param name="view">The area that can be seen, in the same space as <paramref name="position"/>. Only tiles that
  /// touch it are drawn, found by grid row and column so the cost follows the view's size and not the layer's. Null draws
  /// every tile</param>
  void DrawTiles(ISpriteBatchContainer batch, ITexture2DContainer tileset, Vector2 position, float scale = 1f, Rectangle? view = null);

  /// <summary>
  /// Bakes the tiles of a tile or auto layer into a new texture the size of the layer. The caller owns the texture and
  /// should dispose it; like any render target its contents can be lost if the graphics device is reset. To draw a
  /// layer every frame instead, use <see cref="Systems.LDtkTileLayerAddon"/>
  /// </summary>
  /// <param name="tileMap">The tileset texture, loaded with <see cref="LoadTileset"/> when not given</param>
  /// <returns>Will return the baked layer</returns>
  ITexture2DContainer CreateTexture(ITexture2DContainer? tileMap = null);
}
