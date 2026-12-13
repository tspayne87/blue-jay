using BlueJay.Core.Interfaces;
using BlueJay.Events.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace BlueJay.Events.Test
{
  /// <summary>
  /// Keeps an eye on the cost of dispatching to element listeners and of adding and removing them, the way a UI with
  /// many elements that each handle an event uses the queue
  /// </summary>
  public class EventQueuePerformanceTests
  {
    private readonly ITestOutputHelper _output;
    private readonly IEventQueue _queue;

    public EventQueuePerformanceTests(ITestOutputHelper output)
    {
      _output = output;
      _queue = new ServiceCollection()
        .AddSingleton(new Mock<IDeltaService>().Object)
        .AddBlueJayEvents()
        .BuildServiceProvider()
        .CreateScope()
        .ServiceProvider
        .GetRequiredService<IEventQueue>();
    }

    private class SelectLike { }

    /// <summary>
    /// Adds one listener per target, as each element with an @Select handler does
    /// </summary>
    private List<IDisposable> AddTargetedListeners(object[] targets)
    {
      var subscriptions = new List<IDisposable>(targets.Length);
      foreach (var target in targets)
        subscriptions.Add(_queue.AddEventListener<SelectLike>(x => true, target));
      return subscriptions;
    }

    private static object[] Targets(int count)
    {
      var targets = new object[count];
      for (var i = 0; i < count; ++i)
        targets[i] = new object();
      return targets;
    }

    [Fact]
    public void DispatchingToOneOfManyTargetsIsCheap()
    {
      var targets = Targets(500);
      AddTargetedListeners(targets);
      var evt = new SelectLike();

      // Warm up
      for (var i = 0; i < 100; ++i)
        _queue.DispatchEventNow(evt, targets[i]);

      const int runs = 20000;
      var bytes = GC.GetAllocatedBytesForCurrentThread();
      var watch = Stopwatch.StartNew();
      for (var i = 0; i < runs; ++i)
        _queue.DispatchEventNow(evt, targets[i % targets.Length]);
      watch.Stop();
      bytes = (GC.GetAllocatedBytesForCurrentThread() - bytes) / runs;

      var average = watch.Elapsed.TotalMilliseconds * 1000 / runs;
      _output.WriteLine($"Dispatch to one of 500 targeted listeners: {average:0.000} microseconds and {bytes} bytes per dispatch");
      Assert.True(average < 50, $"A dispatch took {average:0.000} microseconds");
    }

    [Fact]
    public void AddingAndRemovingManyTargetedListenersIsCheap()
    {
      var targets = Targets(2000);

      var watch = Stopwatch.StartNew();
      var subscriptions = AddTargetedListeners(targets);
      var added = watch.Elapsed.TotalMilliseconds;
      foreach (var subscription in subscriptions)
        subscription.Dispose();
      watch.Stop();

      _output.WriteLine($"2000 targeted listeners: {added:0.000} ms to add, {watch.Elapsed.TotalMilliseconds - added:0.000} ms to remove");
      Assert.False(_queue.HasListeners<SelectLike>());
      Assert.True(watch.Elapsed.TotalMilliseconds < 500, $"Adding and removing took {watch.Elapsed.TotalMilliseconds:0.000} ms");
    }

    [Fact]
    public void ADispatchWithOneListenerAllocatesLittle()
    {
      _queue.AddEventListener<SelectLike>(x => true);
      var evt = new SelectLike();
      _queue.DispatchEventNow(evt);

      const int runs = 10000;
      var bytes = GC.GetAllocatedBytesForCurrentThread();
      for (var i = 0; i < runs; ++i)
        _queue.DispatchEventNow(evt);
      bytes = (GC.GetAllocatedBytesForCurrentThread() - bytes) / runs;

      _output.WriteLine($"Immediate dispatch to one listener: {bytes} bytes per dispatch");
    }
  }
}
