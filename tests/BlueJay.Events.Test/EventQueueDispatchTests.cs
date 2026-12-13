using BlueJay.Core.Interfaces;
using BlueJay.Events.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace BlueJay.Events.Test
{
  /// <summary>
  /// Tests for how the event queue picks and orders listeners when an event is dispatched
  /// </summary>
  public class EventQueueDispatchTests
  {
    private readonly IServiceProvider _provider;
    private readonly IEventQueue _queue;
    private readonly IEventProcessor _processor;
    private readonly Mock<IDeltaService> _delta = new Mock<IDeltaService>();

    public EventQueueDispatchTests()
    {
      _provider = new ServiceCollection()
        .AddSingleton(_delta.Object)
        .AddBlueJayEvents()
        .BuildServiceProvider()
        .CreateScope()
        .ServiceProvider;
      _queue = _provider.GetRequiredService<IEventQueue>();
      _processor = _provider.GetRequiredService<IEventProcessor>();
    }

    private class BaseEvent { }
    private class DerivedEvent : BaseEvent { }

    private class ClassListener : EventListener<DerivedEvent>
    {
      public int Count { get; private set; }
      public override void Process(IEvent<DerivedEvent> evt) => ++Count;
    }

    private void Run() => _processor.Update();

    [Fact]
    public void ListenerRemovingItselfDoesNotSkipTheNextListener()
    {
      var calls = new List<string>();
      IDisposable? first = null;
      first = _queue.AddEventListener<int>(x => { calls.Add("first"); first!.Dispose(); return true; });
      _queue.AddEventListener<int>(x => { calls.Add("second"); return true; });
      _queue.AddEventListener<int>(x => { calls.Add("third"); return true; });

      _queue.DispatchEvent(1);
      Run();
      Assert.Equal(new[] { "first", "second", "third" }, calls);

      calls.Clear();
      _queue.DispatchEvent(1);
      Run();
      Assert.Equal(new[] { "second", "third" }, calls);
    }

    [Fact]
    public void ListenerRemovedByAnEarlierListenerIsNotCalled()
    {
      var calls = new List<string>();
      IDisposable? second = null;
      _queue.AddEventListener<int>(x => { calls.Add("first"); second!.Dispose(); return true; });
      second = _queue.AddEventListener<int>(x => { calls.Add("second"); return true; });
      _queue.AddEventListener<int>(x => { calls.Add("third"); return true; });

      _queue.DispatchEvent(1);
      Run();
      Assert.Equal(new[] { "first", "third" }, calls);
    }

    [Fact]
    public void ListenerAddedDuringDispatchStartsWithTheNextEvent()
    {
      var calls = new List<string>();
      var added = false;
      _queue.AddEventListener<int>(x =>
      {
        calls.Add("first");
        if (!added)
        {
          added = true;
          _queue.AddEventListener<int>(y => { calls.Add("added"); return true; });
        }
        return true;
      });

      _queue.DispatchEvent(1);
      Run();
      Assert.Equal(new[] { "first" }, calls);

      calls.Clear();
      _queue.DispatchEvent(1);
      Run();
      Assert.Equal(new[] { "first", "added" }, calls);
    }

    [Fact]
    public void EqualWeightsRunInTheOrderTheyWereAdded()
    {
      var calls = new List<int>();
      for (var i = 0; i < 20; ++i)
      {
        var index = i;
        _queue.AddEventListener<int>(x => { calls.Add(index); return true; }, 5);
      }
      _queue.AddEventListener<int>(x => { calls.Add(-1); return true; }, 1);

      _queue.DispatchEvent(1);
      Run();

      var expected = new List<int> { -1 };
      for (var i = 0; i < 20; ++i) expected.Add(i);
      Assert.Equal(expected, calls);
    }

    [Fact]
    public void DerivedEventDispatchedAsItsBaseTypeReachesDerivedListeners()
    {
      var listener = new ClassListener();
      _queue.AddEventListener(listener);
      var callback = 0;
      _queue.AddEventListener<DerivedEvent>(x => { ++callback; return true; });

      BaseEvent evt = new DerivedEvent();
      _queue.DispatchEvent(evt);
      _queue.DispatchEvent<object>(new DerivedEvent());
      Run();

      Assert.Equal(2, listener.Count);
      Assert.Equal(2, callback);
    }

    [Fact]
    public void EventTypesWithTheSameNameDoNotShareListeners()
    {
      var a = 0;
      var b = 0;
      _queue.AddEventListener<SameNameA.Collision>(x => { ++a; return true; });
      _queue.AddEventListener<SameNameB.Collision>(x => { ++b; return true; });

      _queue.DispatchEvent(new SameNameA.Collision());
      Run();

      Assert.Equal(1, a);
      Assert.Equal(0, b);
    }

    [Fact]
    public void DispatchEventOnceIgnoresDuplicatesUntilProcessed()
    {
      var count = 0;
      _queue.AddEventListener<string>(x => { ++count; return true; });

      _queue.DispatchEventOnce("a");
      _queue.DispatchEventOnce("b");
      Run();
      Assert.Equal(1, count);

      _queue.DispatchEventOnce("c");
      Run();
      Assert.Equal(2, count);
    }

    [Fact]
    public void DelayedEventReachesAListenerAddedDuringTheDelay()
    {
      _delta.Setup(x => x.Delta).Returns(100);
      var received = new List<int>();

      _queue.DispatchDelayedEvent(7, 300);
      Run();
      _queue.AddEventListener<int>(x => { received.Add(x); return true; });
      Run();
      Assert.Empty(received);

      Run();
      Assert.Equal(new[] { 7 }, received);
    }

    [Fact]
    public void DelayedEventWithNoListenerWhenItFiresIsDropped()
    {
      _delta.Setup(x => x.Delta).Returns(100);
      var received = 0;

      _queue.DispatchDelayedEvent(7, 100);
      Run();
      _queue.AddEventListener<int>(x => { ++received; return true; });
      Run();

      Assert.Equal(0, received);
    }

    [Fact]
    public void CancellingADelayedEventWithNoListenerYetStopsIt()
    {
      _delta.Setup(x => x.Delta).Returns(100);
      var received = 0;

      var pending = _queue.DispatchDelayedEvent(7, 200);
      _queue.AddEventListener<int>(x => { ++received; return true; });
      pending.Dispose();
      for (var i = 0; i < 4; ++i) Run();

      Assert.Equal(0, received);
    }

    [Fact]
    public void ImmediateEventWithNoListenerIsSkipped()
    {
      var received = 0;

      _queue.DispatchEvent(7);
      _queue.AddEventListener<int>(x => { ++received; return true; });
      Run();

      Assert.Equal(0, received);
    }

    [Fact]
    public void TimeoutCountsFractionalMilliseconds()
    {
      // 60fps frames, three of them are just over 50ms, whole milliseconds would only reach 48ms
      _delta.Setup(x => x.Delta).Returns(16.6667f);
      var fired = 0;
      _queue.Timeout(() => ++fired, 50);

      Run();
      Run();
      Assert.Equal(0, fired);

      Run();
      Assert.Equal(1, fired);
    }

    [Fact]
    public void AFrameDoesNotAllocate()
    {
      // Real services, mocks allocate on every call
      var delta = new BlueJay.Core.DeltaService();
      delta.Advance(TimeSpan.FromMilliseconds(16));
      var provider = new ServiceCollection()
        .AddSingleton<IDeltaService>(delta)
        .AddBlueJayEvents()
        .BuildServiceProvider()
        .CreateScope()
        .ServiceProvider;
      var queue = provider.GetRequiredService<IEventQueue>();
      var processor = provider.GetRequiredService<IEventProcessor>();

      var updates = 0;
      queue.AddEventListener<BlueJay.Events.Lifecycle.UpdateEvent>(x => { ++updates; return true; });
      queue.AddEventListener<BlueJay.Events.Lifecycle.DrawEvent>(x => true);
      queue.Timeout(() => { }, int.MaxValue);

      // Warm up so first call JIT work is not counted
      processor.Update();
      processor.Draw();

      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var i = 0; i < 100; ++i)
      {
        processor.Update();
        processor.Draw();
      }

      Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
      Assert.Equal(101, updates);
    }

    [Fact]
    public void CancelledTimeoutDoesNotRun()
    {
      _delta.Setup(x => x.Delta).Returns(100);
      var fired = 0;
      var timeout = _queue.Timeout(() => ++fired, 200);

      Run();
      timeout.Dispose();
      Run();
      Run();

      Assert.Equal(0, fired);
    }

    [Fact]
    public void TimeoutAddedByATimeoutCallbackRunsOnALaterFrame()
    {
      _delta.Setup(x => x.Delta).Returns(100);
      var calls = new List<string>();
      _queue.Timeout(() =>
      {
        calls.Add("first");
        _queue.Timeout(() => calls.Add("second"));
      });

      Run();
      Assert.Equal(new[] { "first" }, calls);

      Run();
      Assert.Equal(new[] { "first", "second" }, calls);
    }

    [Fact]
    public void TimeoutRunsOnceAndOthersStillRun()
    {
      _delta.Setup(x => x.Delta).Returns(100);
      var calls = new List<string>();
      _queue.Timeout(() => calls.Add("a"), 100);
      _queue.Timeout(() => calls.Add("b"), 100);
      _queue.Timeout(() => calls.Add("c"), 300);

      for (var i = 0; i < 5; ++i) Run();

      Assert.Equal(new[] { "a", "b", "c" }, calls);
    }

    [Fact]
    public void TargetedAndSharedListenersRunTogetherInWeightOrder()
    {
      var target = new object();
      var calls = new List<string>();
      _queue.AddEventListener<int>(x => { calls.Add("shared 2"); return true; }, 2);
      _queue.AddEventListener<int>(x => { calls.Add("target 1"); return true; }, target, 1);
      _queue.AddEventListener<int>(x => { calls.Add("shared 0"); return true; }, 0);
      _queue.AddEventListener<int>(x => { calls.Add("target 3"); return true; }, target, 3);
      _queue.AddEventListener<int>(x => { calls.Add("other"); return true; }, new object(), 1);

      _queue.DispatchEventNow(5, target);
      Assert.Equal(new[] { "shared 0", "target 1", "shared 2", "target 3" }, calls);
    }

    [Fact]
    public void StoppingInATargetedListenerStopsTheSharedOnesAfterIt()
    {
      var target = new object();
      var calls = new List<string>();
      _queue.AddEventListener<int>(x => { calls.Add("target"); return false; }, target, 1);
      _queue.AddEventListener<int>(x => { calls.Add("shared"); return true; }, 2);

      Assert.False(_queue.DispatchEventNow(5, target));
      Assert.Equal(new[] { "target" }, calls);
    }

    private class WideListener : EventListener<int>
    {
      public int Count { get; private set; }
      public WideListener(object target) { ProcessTarget = target; }
      public override bool ShouldProcess(IEvent<int> evt) => true;
      public override void Process(IEvent<int> evt) => ++Count;
    }

    [Fact]
    public void AListenerThatDecidesForItselfSeesEveryTarget()
    {
      // Overriding ShouldProcess means the target is not the whole rule, so the queue does not file it under its target
      var listener = new WideListener(new object());
      _queue.AddEventListener(listener);

      _queue.DispatchEventNow(5, new object());
      _queue.DispatchEventNow(5);
      Assert.Equal(2, listener.Count);
    }

    [Fact]
    public void ADispatchInsideAListenerDoesNotChangeTheOuterEvent()
    {
      var outer = new object();
      var inner = new object();
      object? seenAfter = null;
      var innerRan = false;
      _queue.AddEventListener<int>((x, t) =>
      {
        _queue.DispatchEventNow(x + 1, inner);
        return true;
      }, outer, 1);
      _queue.AddEventListener<int>((x, t) => { innerRan = true; return false; }, inner);
      _queue.AddEventListener<int>((x, t) => { seenAfter = t; return true; }, outer, 2);

      Assert.True(_queue.DispatchEventNow(1, outer));
      Assert.True(innerRan);
      Assert.Same(outer, seenAfter);
    }

    [Fact]
    public void RemovingTheLastListenerOfATargetLeavesNoListeners()
    {
      var target = new object();
      var calls = 0;
      var subscription = _queue.AddEventListener<int>(x => { calls++; return true; }, target);
      subscription.Dispose();
      subscription.Dispose();

      Assert.False(_queue.HasListeners<int>());
      _queue.DispatchEventNow(5, target);
      Assert.Equal(0, calls);

      _queue.AddEventListener<int>(x => { calls++; return true; }, target);
      _queue.DispatchEventNow(5, target);
      Assert.Equal(1, calls);
    }

    private class TargetedListener : EventListener<int>
    {
      public readonly List<object?> Targets = new List<object?>();
      public TargetedListener(object? target) { ProcessTarget = target; }
      public override void Process(IEvent<int> evt) => Targets.Add(evt.Target);
    }

    [Fact]
    public void ListenersFollowOneTargetRule()
    {
      var target = new object();
      var other = new object();
      var any = new List<object?>();
      var onlyTarget = new List<object?>();
      var onlyUntargeted = new List<object?>();
      _queue.AddEventListener<int>((x, t) => { any.Add(t); return true; });
      _queue.AddEventListener<int>((x, t) => { onlyTarget.Add(t); return true; }, target);
      _queue.AddEventListener<int>((x, t) => { onlyUntargeted.Add(t); return true; }, (object?)null);
      var classAny = new TargetedListener(null);
      var classTarget = new TargetedListener(target);
      _queue.AddEventListener(classAny);
      _queue.AddEventListener(classTarget);

      _queue.DispatchEvent(1);
      _queue.DispatchEvent(2, target);
      _queue.DispatchEvent(3, other);
      Run();

      Assert.Equal(new[] { null, target, other }, any);
      Assert.Equal(new[] { null, target, other }, classAny.Targets);
      Assert.Equal(new[] { target }, onlyTarget);
      Assert.Equal(new[] { target }, classTarget.Targets);
      Assert.Equal(new object?[] { null }, onlyUntargeted);
    }

    [Fact]
    public void GameCodeCanNotRunTheFrameLoop()
    {
      var methods = typeof(IEventQueue).GetMethods().Select(x => x.Name).ToArray();
      Assert.DoesNotContain("Tick", methods);
      Assert.DoesNotContain("Update", methods);
      Assert.DoesNotContain("Draw", methods);
    }

    [Fact]
    public void DispatchEventNowRunsListenersBeforeReturning()
    {
      var calls = 0;
      _queue.AddEventListener<int>(x => { calls++; return true; });

      Assert.True(_queue.DispatchEventNow(1));
      Assert.Equal(1, calls);

      // Nothing was queued, so the next frame does not run it again
      Run();
      Assert.Equal(1, calls);
    }

    [Fact]
    public void DispatchEventNowReportsStoppedPropagation()
    {
      var second = 0;
      _queue.AddEventListener<int>(x => false);
      _queue.AddEventListener<int>(x => { second++; return true; });

      Assert.False(_queue.DispatchEventNow(1));
      Assert.Equal(0, second);
    }

    [Fact]
    public void DispatchEventNowOnlyReachesListenersForItsTarget()
    {
      var target = new object();
      var targeted = 0;
      var untargetedOnly = 0;
      var everything = 0;
      _queue.AddEventListener<int>(x => { targeted++; return true; }, target);
      _queue.AddEventListener<int>(x => { untargetedOnly++; return true; }, (object?)null);
      _queue.AddEventListener<int>(x => { everything++; return true; });

      _queue.DispatchEventNow(1, target);
      _queue.DispatchEventNow(1);

      Assert.Equal(1, targeted);
      Assert.Equal(1, untargetedOnly);
      Assert.Equal(2, everything);
    }

    [Fact]
    public void DispatchEventNowWithNoListenersContinues()
    {
      Assert.True(_queue.DispatchEventNow("nobody listens"));
    }
  }
}

namespace BlueJay.Events.Test.SameNameA
{
  public class Collision { }
}

namespace BlueJay.Events.Test.SameNameB
{
  public class Collision { }
}
