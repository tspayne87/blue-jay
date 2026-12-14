using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Containers;
using BlueJay.Core.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BlueJay.LDtk.Systems;

/// <summary>
/// Draws LDtk maps: first the background color of each level (<see cref="LDtkLevelAddon"/>), then the tile and auto
/// layers (<see cref="LDtkTileLayerAddon"/>) straight from their tiles, so nothing is baked into a texture that has to be
/// kept or rebuilt. Layers are drawn in entity layer order; layers hidden in LDtk are skipped. Register it before the
/// systems that draw on top of the map
/// </summary>
public class LDtkRenderingSystem : IDrawSystem
{
  private readonly ISpriteBatchContainer _batch;
  private readonly IQuery<PositionAddon, LDtkLevelAddon> _levels;
  private readonly IQuery<PositionAddon, LDtkTileLayerAddon> _layers;
  private readonly ICamera? _camera;

  /// <summary>
  /// Constructor to build out the system
  /// </summary>
  /// <param name="batch">The sprite batch to draw with</param>
  /// <param name="levels">The entities holding a level whose background is drawn</param>
  /// <param name="layers">The entities holding a layer to draw</param>
  /// <param name="camera">The camera, when the view has one</param>
  public LDtkRenderingSystem(ISpriteBatchContainer batch, IQuery<PositionAddon, LDtkLevelAddon> levels,
    IQuery<PositionAddon, LDtkTileLayerAddon> layers, ICamera? camera = null)
  {
    _batch = batch;
    _levels = levels;
    _layers = layers;
    _camera = camera;
  }

  /// <inheritdoc />
  public void OnDraw()
  {
    // Point sampling keeps scaled pixel art sharp
    _batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: _camera?.GetTransformMatrix);

    foreach (var entity in _levels)
    {
      var la = entity.GetAddon<LDtkLevelAddon>();
      if (la.Level == null || la.Level.BackgroundColor.A == 0)
        continue;

      var at = entity.GetAddon<PositionAddon>().Position + la.Level.WorldPosition.ToVector2() * la.Scale;
      var size = la.Level.Size.ToVector2() * la.Scale;
      _batch.DrawRectangle((int)MathF.Round(size.X), (int)MathF.Round(size.Y), at, la.Level.BackgroundColor);
    }

    foreach (var entity in _layers)
    {
      var la = entity.GetAddon<LDtkTileLayerAddon>();
      if (la.Layer == null || la.Tileset == null || !la.Layer.Visible)
        continue;

      var origin = entity.GetAddon<PositionAddon>().Position;
      var placement = (la.Layer.Level.WorldPosition + la.Layer.Offset).ToVector2();
      la.Layer.DrawTiles(_batch, la.Tileset, origin + placement * la.Scale, la.Scale);
    }
    _batch.End();
  }
}
