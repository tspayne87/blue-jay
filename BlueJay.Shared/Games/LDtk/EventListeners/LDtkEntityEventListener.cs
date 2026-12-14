using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.LDtk.Events;

namespace BlueJay.Shared.Games.LDtk.EventListeners
{
  /// <summary>
  /// Adds an entity for each entity of a loaded LDtk level that LDtk shows as a tile, drawing that tile where the entity is
  /// </summary>
  internal class LDtkEntityEventListener : EventListener<LDtkLoadEntityEvent>
  {
    /// <summary>
    /// The entity layer the map's entities are drawn on, above every map layer
    /// </summary>
    public const string LayerName = "ldtk-entities";

    private readonly IEntityCollection _entities;

    public LDtkEntityEventListener(IEntityCollection entities)
    {
      _entities = entities;
    }

    public override void Process(IEvent<LDtkLoadEntityEvent> evt)
    {
      var ldtk = evt.Data.Entity;
      if (!evt.Data.Layer.Visible)
        return;

      var tile = ldtk.Tile;
      if (tile == null)
        return;

      // The tile is drawn as one frame of its tileset, seen as a sheet of tiles the size of this one
      var source = tile.SourceRectangle;
      var cols = tile.Texture.Width / source.Width;
      var rows = tile.Texture.Height / source.Height;
      var frame = source.Y / source.Height * cols + source.X / source.Width;
      var bounds = SampleMap.ToScreen(evt.Data.Level.WorldPosition + evt.Data.Layer.Offset + ldtk.Position, ldtk.Size);

      var entity = _entities.Add(_entities.Create(), LayerName, 100);
      entity.Add(new PositionAddon(bounds.Location.ToVector2()));
      entity.Add(new SizeAddon(new Size(bounds.Width, bounds.Height)));
      entity.Add(new TextureAddon(tile.Texture));
      entity.Add(new SpriteSheetAddon(cols, rows));
      entity.Add(new FrameAddon(cols * rows, 0, frame));
    }
  }
}
