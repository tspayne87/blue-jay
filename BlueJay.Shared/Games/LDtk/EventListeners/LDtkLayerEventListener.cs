using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.LDtk;
using BlueJay.LDtk.Events;
using BlueJay.LDtk.Systems;

namespace BlueJay.Shared.Games.LDtk.EventListeners
{
  /// <summary>
  /// Adds an entity for each tile layer of a loaded LDtk level, drawn by <see cref="LDtkRenderingSystem"/>.
  /// Layers arrive bottom layer first, so each one is put on its own entity layer above the ones before it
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

      // The position is where the world's origin is drawn, the system places the layer from its level and offset
      var entity = _entities.Add(_entities.Create(), $"ldtk-{layer.Identifier}", _weight++);
      entity.Add(new PositionAddon(SampleMap.Offset.ToVector2()));
      entity.Add(new LDtkTileLayerAddon(layer, layer.LoadTileset(), SampleMap.Scale));
    }
  }
}
