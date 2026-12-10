using BenchmarkDotNet.Attributes;
using BlueJay.Core;
using BlueJay.Core.Interfaces;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.Events.Lifecycle;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Measures the cost of a frame of the event queue, only uses the public API
/// </summary>
[MemoryDiagnoser]
public class EventBenchmarks
{
  /// <summary>
  /// How many long running timeouts are waiting while frames run
  /// </summary>
  [Params(0, 100)]
  public int PendingTimeouts;

  private IServiceScope _scope = null!;
  private IEventQueue _queue = null!;
  private IEventProcessor _processor = null!;
  private int _updates;

  private class MissingListenerEvent { }

  [GlobalSetup]
  public void Setup()
  {
    var delta = new DeltaService();
    delta.Advance(TimeSpan.FromMilliseconds(16));
    _scope = new ServiceCollection()
      .AddSingleton<IDeltaService>(delta)
      .AddBlueJayEvents()
      .BuildServiceProvider()
      .CreateScope();
    _queue = _scope.ServiceProvider.GetRequiredService<IEventQueue>();
    _processor = _scope.ServiceProvider.GetRequiredService<IEventProcessor>();

    // Like a view: one update and one draw listener
    _queue.AddEventListener<UpdateEvent>(x => { ++_updates; return true; });
    _queue.AddEventListener<DrawEvent>(x => true);
    _queue.AddEventListener<int>(x => true);

    for (var i = 0; i < PendingTimeouts; ++i)
      _queue.Timeout(() => { }, int.MaxValue);
  }

  [GlobalCleanup]
  public void Cleanup() => _scope.Dispose();

  [Benchmark]
  public int Frame()
  {
    _processor.Update();
    _processor.Draw();
    return _updates;
  }

  [Benchmark]
  public void DispatchWithNoListener() => _queue.DispatchEvent(new MissingListenerEvent());

  [Benchmark]
  public void DispatchAndProcess()
  {
    _queue.DispatchEvent(1);
    _processor.Update();
  }
}
