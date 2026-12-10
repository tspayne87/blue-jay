using BenchmarkDotNet.Attributes;
using BlueJay.Common.Addons;
using BlueJay.Component.System;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Core.Interfaces;
using BlueJay.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;

/// <summary>
/// Measures the per call cost of reading and writing addons and of creating entities, only uses the public API
/// </summary>
[MemoryDiagnoser]
public class EntityBenchmarks
{
  private IServiceScope _scope = null!;
  private IServiceProvider _provider = null!;
  private IEntity _entity = null!;

  [GlobalSetup]
  public void Setup()
  {
    _scope = new ServiceCollection()
      .AddScoped<IDeltaService, DeltaService>()
      .AddBlueJayEvents()
      .AddBlueJaySystem()
      .BuildServiceProvider()
      .CreateScope();
    _provider = _scope.ServiceProvider;

    // Eight addons, position first and velocity last so lookups cover both ends
    _entity = _provider.AddEntity();
    _entity.Add(new PositionAddon(Vector2.One));
    _entity.Add(new ColorAddon(Color.White));
    _entity.Add(new SizeAddon(1, 1));
    _entity.Add(new BoundsAddon(0, 0, 1, 1));
    _entity.Add(new DebugAddon());
    _entity.Add(new FrameAddon(1, 1));
    _entity.Add(new SpriteEffectsAddon());
    _entity.Add(new VelocityAddon(Vector2.One));
  }

  [GlobalCleanup]
  public void Cleanup() => _scope.Dispose();

  [Benchmark]
  public float GetFirstAddon() => _entity.GetAddon<PositionAddon>().Position.X;

  [Benchmark]
  public float GetLastAddon() => _entity.GetAddon<VelocityAddon>().Velocity.X;

  [Benchmark]
  public bool UpdateAddonNoListeners()
  {
    var pa = _entity.GetAddon<PositionAddon>();
    pa.Position += Vector2.One;
    return _entity.Update(pa);
  }

  [Benchmark]
  public long CreateAndRemoveEntityWithSixAddons()
  {
    var entity = _provider.AddEntity();
    entity.Add(new PositionAddon(Vector2.One));
    entity.Add(new ColorAddon(Color.White));
    entity.Add(new SizeAddon(1, 1));
    entity.Add(new BoundsAddon(0, 0, 1, 1));
    entity.Add(new VelocityAddon(Vector2.One));
    entity.Add(new FrameAddon(1, 1));
    _provider.RemoveEntity(entity);
    return entity.Id;
  }
}
