using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using BlueJay.Events.Interfaces;
using BlueJay.LDtk.Data;
using BlueJay.LDtk.Events;
using BlueJay.Utils;

namespace BlueJay.LDtk;

/// <summary>
/// Loads LDtk projects and dispatches an event for each world, level, layer and entity in them
/// </summary>
public class LDtkService : ILDtkService
{
  private readonly IEventQueue _queue;
  private readonly IContentManagerContainer _content;
  private readonly IGraphicsDeviceContainer _graphics;
  private readonly ISpriteBatchContainer _spriteBatch;

  /// <summary>
  /// Constructor to build out the service
  /// </summary>
  /// <param name="queue">The event queue of the view the project is loaded in</param>
  /// <param name="content">The content manager projects and their textures are loaded through</param>
  /// <param name="graphics">The graphics device, used to bake tile layers into textures</param>
  /// <param name="spriteBatch">The sprite batch, used to bake tile layers into textures</param>
  public LDtkService(IEventQueue queue, IContentManagerContainer content, IGraphicsDeviceContainer graphics, ISpriteBatchContainer spriteBatch)
  {
    _queue = queue ?? throw new ArgumentNullException(nameof(queue), "Event queue cannot be null");
    _content = content ?? throw new ArgumentNullException(nameof(content), "Content manager cannot be null");
    _graphics = graphics ?? throw new ArgumentNullException(nameof(graphics), "Graphics device cannot be null");
    _spriteBatch = spriteBatch ?? throw new ArgumentNullException(nameof(spriteBatch), "Sprite batch cannot be null");
  }

  /// <inheritdoc />
  public IReadOnlyList<ILDtkWorld> LoadFile(string assetName)
  {
    var project = new LDtkProject(_content.Load<LDtkObject>(assetName), assetName, _content, _graphics, _spriteBatch);

    foreach (var world in project.Worlds)
    {
      _queue.DispatchEvent(new LDtkLoadWorldEvent(world));

      foreach (var level in world.LevelList)
      {
        _queue.DispatchEvent(new LDtkLoadLevelEvent(world, level));

        // Bottom layer first, so layers are created in the order they are drawn
        for (var i = level.LayerList.Count - 1; i >= 0; --i)
        {
          var layer = level.LayerList[i];
          _queue.DispatchEvent(new LDtkLoadLayerEvent(world, level, layer));

          foreach (var entity in layer.EntityList)
            _queue.DispatchEvent(new LDtkLoadEntityEvent(world, level, layer, entity));
        }
      }
    }
    return project.Worlds;
  }
}
