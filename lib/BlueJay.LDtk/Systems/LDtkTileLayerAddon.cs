using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Container;
using BlueJay.LDtk.Data;

namespace BlueJay.LDtk.Systems;

/// <summary>
/// Draws a tile or auto layer of an LDtk level with <see cref="LDtkRenderingSystem"/>. The entity's
/// <c>PositionAddon</c> is where the world's origin is drawn; the layer is placed from there by its level's world
/// position and its offset
/// </summary>
public struct LDtkTileLayerAddon : IAddon
{
  /// <summary>
  /// The layer to draw
  /// </summary>
  public ILDtkLayerInstance Layer { get; set; }

  /// <summary>
  /// The texture of the layer's tileset
  /// </summary>
  public ITexture2DContainer Tileset { get; set; }

  /// <summary>
  /// How many drawn pixels each map pixel takes
  /// </summary>
  public float Scale { get; set; }

  /// <summary>
  /// Constructor to build out the addon
  /// </summary>
  /// <param name="layer">The layer to draw</param>
  /// <param name="tileset">The texture of the layer's tileset</param>
  /// <param name="scale">How many drawn pixels each map pixel takes</param>
  public LDtkTileLayerAddon(ILDtkLayerInstance layer, ITexture2DContainer tileset, float scale = 1f)
  {
    Layer = layer;
    Tileset = tileset;
    Scale = scale;
  }
}
