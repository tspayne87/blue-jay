using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Containers;
using BlueJay.Core.Interfaces;
using BlueJay.Utils;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BlueJay.LDtk.Systems;

/// <summary>
/// Draws LDtk maps: first the background color of each level (<see cref="LDtkLevelAddon"/>), then the tile and auto
/// layers (<see cref="LDtkTileLayerAddon"/>) straight from their tiles, so nothing is baked into a texture that has to be
/// kept or rebuilt. Only the tiles on screen are drawn, worked out from the screen size and the camera. Layers are drawn
/// in entity layer order; layers hidden in LDtk are skipped. Register it before the systems that draw on top of the map
/// </summary>
public class LDtkRenderingSystem : IDrawSystem
{
  private readonly ISpriteBatchContainer _batch;
  private readonly IQuery<PositionAddon, LDtkLevelAddon> _levels;
  private readonly IQuery<PositionAddon, LDtkTileLayerAddon> _layers;
  private readonly ICamera? _camera;
  private readonly IScreenViewport? _screen;

  /// <summary>
  /// Constructor to build out the system
  /// </summary>
  /// <param name="batch">The sprite batch to draw with</param>
  /// <param name="levels">The entities holding a level whose background is drawn</param>
  /// <param name="layers">The entities holding a layer to draw</param>
  /// <param name="camera">The camera, when the view has one</param>
  /// <param name="screen">The screen size, used to skip tiles off screen; every tile is drawn without it</param>
  public LDtkRenderingSystem(ISpriteBatchContainer batch, IQuery<PositionAddon, LDtkLevelAddon> levels,
    IQuery<PositionAddon, LDtkTileLayerAddon> layers, ICamera? camera = null, IScreenViewport? screen = null)
  {
    _batch = batch;
    _levels = levels;
    _layers = layers;
    _camera = camera;
    _screen = screen;
  }

  /// <inheritdoc />
  public void OnDraw()
  {
    // Point sampling keeps scaled pixel art sharp
    var transform = _camera?.GetTransformMatrix;
    _batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: transform);
    var view = View(transform);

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
      la.Layer.DrawTiles(_batch, la.Tileset, origin + placement * la.Scale, la.Scale, view);
    }
    _batch.End();
  }

  /// <summary>
  /// The part of the drawing space that ends up on screen: the screen itself, or with a camera the screen's corners taken
  /// back through its transform
  /// </summary>
  /// <param name="transform">The camera's transform, if there is one</param>
  /// <returns>Will return the area, or null to draw everything when the screen size is not known</returns>
  private Rectangle? View(Matrix? transform)
  {
    if (_screen == null || _screen.Width <= 0 || _screen.Height <= 0)
      return null;
    if (transform == null)
      return new Rectangle(0, 0, _screen.Width, _screen.Height);

    var inverse = Matrix.Invert(transform.Value);
    var a = Vector2.Transform(Vector2.Zero, inverse);
    var b = Vector2.Transform(new Vector2(_screen.Width, 0), inverse);
    var c = Vector2.Transform(new Vector2(0, _screen.Height), inverse);
    var d = Vector2.Transform(new Vector2(_screen.Width, _screen.Height), inverse);
    var min = Vector2.Min(Vector2.Min(a, b), Vector2.Min(c, d));
    var max = Vector2.Max(Vector2.Max(a, b), Vector2.Max(c, d));
    var left = (int)MathF.Floor(min.X);
    var top = (int)MathF.Floor(min.Y);
    return new Rectangle(left, top, (int)MathF.Ceiling(max.X) - left, (int)MathF.Ceiling(max.Y) - top);
  }
}
