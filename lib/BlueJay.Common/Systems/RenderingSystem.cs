using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Containers;
using BlueJay.Core.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BlueJay.Common.Systems
{
  /// <summary>
  /// Draws every entity that has a <see cref="PositionAddon"/> and a <see cref="TextureAddon"/>
  /// </summary>
  /// <remarks>
  /// Optional addons change how the texture is drawn:
  /// <list type="bullet">
  ///   <item><see cref="ColorAddon"/> tints it, white when missing</item>
  ///   <item><see cref="SizeAddon"/> stretches it to that size, the texture or frame size when missing</item>
  ///   <item><see cref="SpriteEffectsAddon"/> flips it</item>
  ///   <item><see cref="FrameAddon"/> with <see cref="SpriteSheetAddon"/> draws one frame of a sprite sheet</item>
  /// </list>
  /// When an <see cref="ICamera"/> is registered its transform is applied to everything drawn. Layers named by a registered
  /// <see cref="SeparatelyDrawnLayer"/> (such as the UI's) are skipped, since their own draw system draws them.
  /// </remarks>
  public class RenderingSystem : IDrawSystem
  {
    /// <summary>
    /// The sprite batch to draw with
    /// </summary>
    private readonly ISpriteBatchContainer _batch;

    /// <summary>
    /// The entities to draw
    /// </summary>
    private readonly IQuery _entities;

    /// <summary>
    /// The camera whose transform is applied, if one is registered
    /// </summary>
    private readonly ICamera? _camera;

    /// <summary>
    /// Constructor to build out the rendering system
    /// </summary>
    /// <param name="batch">The sprite batch to draw with</param>
    /// <param name="entities">The entities to draw</param>
    /// <param name="camera">The camera to draw through, optional</param>
    /// <param name="separatelyDrawn">Layers drawn by their own draw system, which are skipped</param>
    public RenderingSystem(ISpriteBatchContainer batch, IQuery<PositionAddon, TextureAddon> entities, ICamera? camera = null,
      IEnumerable<SeparatelyDrawnLayer>? separatelyDrawn = null)
    {
      _batch = batch;
      var skip = separatelyDrawn?.Select(x => x.Name).Distinct().ToArray() ?? [];
      _entities = skip.Length > 0 ? entities.ExcludeLayer(skip) : entities;
      _camera = camera;
    }

    /// <inheritdoc />
    public void OnDraw()
    {
      _batch.Begin(transformMatrix: _camera?.GetTransformMatrix);
      foreach (var entity in _entities)
      {
        var tc = entity.GetAddon<TextureAddon>();
        if (tc.Texture == null)
          continue;

        var pc = entity.GetAddon<PositionAddon>();
        var color = entity.TryGetAddon<ColorAddon>(out var ca) ? ca.Color : Color.White;
        var effects = entity.TryGetAddon<SpriteEffectsAddon>(out var sea) ? sea.Effects : SpriteEffects.None;
        var hasSize = entity.TryGetAddon<SizeAddon>(out var sa);

        if (entity.TryGetAddon<FrameAddon>(out var fa) && entity.TryGetAddon<SpriteSheetAddon>(out var ssa) && ssa.Rows > 0 && ssa.Cols > 0)
        {
          if (hasSize)
            _batch.DrawFrame(tc.Texture, Destination(pc, sa), ssa.Rows, ssa.Cols, fa.Frame, color, effects: effects);
          else
            _batch.DrawFrame(tc.Texture, pc.Position, ssa.Rows, ssa.Cols, fa.Frame, color, effects: effects);
        }
        else if (hasSize)
        {
          _batch.Draw(tc.Texture, Destination(pc, sa), null, color, 0f, Vector2.Zero, effects, 0f);
        }
        else
        {
          _batch.Draw(tc.Texture, pc.Position, null, color, 0f, Vector2.Zero, 1f, effects, 0f);
        }
      }
      _batch.End();
    }

    /// <summary>
    /// The rectangle an entity with a size is drawn into
    /// </summary>
    private static Rectangle Destination(PositionAddon position, SizeAddon size)
      => new Rectangle(position.Position.ToPoint(), new Point(size.Size.Width, size.Size.Height));
  }
}
