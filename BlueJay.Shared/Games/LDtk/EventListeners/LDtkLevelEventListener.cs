using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.LDtk.Events;
using BlueJay.LDtk.Systems;

namespace BlueJay.Shared.Games.LDtk.EventListeners
{
  /// <summary>
  /// Adds an entity for each level of a loaded LDtk map, so <see cref="LDtkRenderingSystem"/> draws its background color
  /// under its layers
  /// </summary>
  internal class LDtkLevelEventListener : EventListener<LDtkLoadLevelEvent>
  {
    private readonly IEntityCollection _entities;

    public LDtkLevelEventListener(IEntityCollection entities)
    {
      _entities = entities;
    }

    public override void Process(IEvent<LDtkLoadLevelEvent> evt)
    {
      var entity = _entities.Add(_entities.Create(), "ldtk-levels");
      entity.Add(new PositionAddon(SampleMap.Offset.ToVector2()));
      entity.Add(new LDtkLevelAddon(evt.Data.Level, SampleMap.Scale));
    }
  }
}
