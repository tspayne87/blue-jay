using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using BlueJay.Common.Addons;
using BlueJay.Component.System;
using BlueJay.Core;
using BlueJay.Core.Interfaces;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;

BenchmarkSwitcher.FromAssembly(typeof(QueryBenchmarks).Assembly).Run(args);

/// <summary>
/// Measures the per frame cost of walking queries, only uses the public API so it can be run against older versions
/// </summary>
[MemoryDiagnoser]
public class QueryBenchmarks
{
  /// <summary>
  /// The number of entities spread across the layers
  /// </summary>
  [Params(10_000)]
  public int Entities;

  private IServiceScope _scope = null!;
  private IQuery<PositionAddon> _dense = null!;
  private IQuery<PositionAddon, VelocityAddon> _sparse = null!;
  private IQuery<PositionAddon, ColorAddon, SizeAddon, BoundsAddon> _fourAddons = null!;
  private IQuery _layerFiltered = null!;

  [GlobalSetup]
  public void Setup()
  {
    var provider = new ServiceCollection()
      .AddScoped<IDeltaService, DeltaService>()
      .AddBlueJayEvents()
      .AddBlueJaySystem()
      .BuildServiceProvider();
    _scope = provider.CreateScope();
    var sp = _scope.ServiceProvider;

    string[] layers = ["background", "world", "ui"];
    for (var i = 0; i < Entities; ++i)
    {
      var entity = sp.AddEntity(layers[i % layers.Length], i % layers.Length);
      if (i % 10 != 0) entity.Add(new PositionAddon(new Vector2(i, i)));         // ~90%
      if (i % 10 == 1) entity.Add(new VelocityAddon(Vector2.One));                // ~10%
      if (i % 2 == 0) entity.Add(new ColorAddon(Color.White));
      if (i % 3 == 0) entity.Add(new SizeAddon(1, 1));
      if (i % 5 == 0) entity.Add(new BoundsAddon(0, 0, 1, 1));
    }

    _dense = sp.GetRequiredService<IQuery<PositionAddon>>();
    _sparse = sp.GetRequiredService<IQuery<PositionAddon, VelocityAddon>>();
    _fourAddons = sp.GetRequiredService<IQuery<PositionAddon, ColorAddon, SizeAddon, BoundsAddon>>();
    _layerFiltered = sp.GetRequiredService<IQuery<PositionAddon>>().WhereLayer("world");
  }

  [GlobalCleanup]
  public void Cleanup() => _scope.Dispose();

  [Benchmark(Baseline = true)]
  public int DenseQuery()
  {
    var count = 0;
    foreach (var entity in _dense)
      ++count;
    return count;
  }

  [Benchmark]
  public int SparseQuery()
  {
    var count = 0;
    foreach (var entity in _sparse)
      ++count;
    return count;
  }

  [Benchmark]
  public int FourAddonQuery()
  {
    var count = 0;
    foreach (var entity in _fourAddons)
      ++count;
    return count;
  }

  [Benchmark]
  public int LayerFilteredQuery()
  {
    var count = 0;
    foreach (var entity in _layerFiltered)
      ++count;
    return count;
  }

  [Benchmark]
  public float DenseQueryWithGetAddon()
  {
    var sum = 0f;
    foreach (var entity in _dense)
      sum += entity.GetAddon<PositionAddon>().Position.X;
    return sum;
  }
}
