using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Interfaces;

namespace BlueJay.Common.Systems
{
  /// <summary>
  /// Velocity system is meant to update the position based on the velocity
  /// </summary>
  /// <remarks>
  /// Velocity is in units per second, each update moves the position by the velocity times the frame time.
  /// </remarks>
  public class VelocitySystem : IUpdateSystem
  {
    /// <summary>
    /// The entities that we want to update the position based on the velocity
    /// </summary>
    private readonly IQuery<PositionAddon, VelocityAddon> _entities;

    /// <summary>
    /// The delta service with the time since the last frame
    /// </summary>
    private readonly IDeltaService _delta;

    /// <summary>
    /// Constructor method to build out the velocity system
    /// </summary>
    /// <param name="entities">The entities that we want to update the position based on the velocity</param>
    /// <param name="delta">The delta service with the time since the last frame</param>
    public VelocitySystem(IQuery<PositionAddon, VelocityAddon> entities, IDeltaService delta)
    {
      _entities = entities;
      _delta = delta;
    }

    /// <inheritdoc />
    public void OnUpdate()
    {
      var seconds = (float)_delta.DeltaSeconds;
      foreach (var entity in _entities)
      {
        var pa = entity.GetAddon<PositionAddon>();
        var va = entity.GetAddon<VelocityAddon>();

        pa.Position += va.Velocity * seconds;
        entity.Update(pa);
      }
    }
  }
}
