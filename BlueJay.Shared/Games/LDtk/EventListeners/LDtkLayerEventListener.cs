using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.LDtk;
using BlueJay.LDtk.Events;
using Microsoft.Xna.Framework;

namespace BlueJay.Shared.Games.LDtk.EventListeners
{
  /// <summary>
  /// Bakes each tile layer of a loaded LDtk level into a texture and adds an entity drawing it. Layers arrive bottom
  /// layer first, so each one is put on its own entity layer above the ones before it
  /// </summary>
  internal class LDtkLayerEventListener : EventListener<LDtkLoadLayerEvent>
  {
    private readonly IEntityCollection _entities;

    /// <summary>
    /// The weight of the next entity layer, so later LDtk layers draw on top
    /// </summary>
    private int _weight;

    public LDtkLayerEventListener(IEntityCollection entities)
    {
      _entities = entities;
    }

    public override void Process(IEvent<LDtkLoadLayerEvent> evt)
    {
      var layer = evt.Data.Layer;
      if (layer.InstanceType != LayerType.Tiles && layer.InstanceType != LayerType.AutoLayer)
        return;

      var texture = layer.CreateTexture();
      var bounds = SampleMap.ToScreen(Point.Zero, new Point(texture.Width, texture.Height));

      var entity = _entities.Add(_entities.Create(), $"ldtk-{layer.Identifier}", _weight++);
      entity.Add(new PositionAddon(bounds.Location.ToVector2()));
      entity.Add(new SizeAddon(new Size(bounds.Width, bounds.Height)));
      entity.Add(new TextureAddon(texture));
    }
  }
}
