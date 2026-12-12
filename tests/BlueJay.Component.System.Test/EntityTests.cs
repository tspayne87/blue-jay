using Microsoft.Extensions.DependencyInjection;
using BlueJay.Events;
using BlueJay.Common.Addons;
using BlueJay.Component.System.Events;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Moq;

namespace BlueJay.Component.System.Test
{
  [Collection("KeyHelper Tests")]
  public class EntityTests
  {
    /// <summary>
    /// A mocked queue that reports listeners for the addon events, so the entity dispatches them
    /// </summary>
    private static Mock<IEventQueue> ListeningQueue()
    {
      var events = new Mock<IEventQueue>();
      events.Setup(x => x.HasListeners<AddAddonEvent>()).Returns(true);
      events.Setup(x => x.HasListeners<RemoveAddonEvent>()).Returns(true);
      events.Setup(x => x.HasListeners<UpdateAddonEvent>()).Returns(true);
      return events;
    }

    public EntityTests()
    {
      KeyHelper.SetNext(AddonKey.One);
    }

    [Fact]
    public void AddAddon()
    {
      var vector = new Vector2(15, 10);
      var layers = new Mock<ILayers>();
      var layer = new Mock<ILayer>();
      var events = ListeningQueue();

      layers.Setup(x => x[It.IsAny<string>()])
        .Returns(layer.Object);

      var entity = new Entity(events.Object);

      Assert.True(entity.Add(new PositionAddon(vector)));
      events.Verify(x => x.DispatchEvent(It.IsAny<AddAddonEvent>(), entity));
      Assert.True(entity.MatchKey(KeyHelper.Create<PositionAddon>()));
      Assert.False(entity.MatchKey(KeyHelper.Create<DebugAddon>()));

      var pa = entity.GetAddon<PositionAddon>();
      Assert.Equal(vector, pa.Position);

      Assert.False(entity.Add(new PositionAddon(vector)));
    }

    [Fact]
    public void RemoveAddon()
    {
      var vector = new Vector2(15, 10);
      var layers = new Mock<ILayers>();
      var layer = new Mock<ILayer>();
      var events = ListeningQueue();

      layers.Setup(x => x[It.IsAny<string>()])
        .Returns(layer.Object);

      var entity = new Entity(events.Object);

      Assert.True(entity.Add(new PositionAddon(vector)));
      Assert.True(entity.MatchKey(KeyHelper.Create<PositionAddon>()));

      Assert.True(entity.Remove<PositionAddon>());
      events.Verify(x => x.DispatchEvent(It.IsAny<RemoveAddonEvent>(), entity));
      Assert.False(entity.MatchKey(KeyHelper.Create<PositionAddon>()));

      var pa = new PositionAddon(vector);
      Assert.True(entity.Add(pa));
      Assert.True(entity.Add(new SizeAddon(10, 10)));

      Assert.True(entity.Remove(pa));
      Assert.False(entity.MatchKey(KeyHelper.Create<PositionAddon>()));
      Assert.True(entity.MatchKey(KeyHelper.Create<SizeAddon>()));

      /// Try to remove it again
      Assert.False(entity.Remove(pa));
    }

    [Fact]
    public void UpdateAddon()
    {
      var vector = new Vector2(15, 10);
      var layers = new Mock<ILayers>();
      var layer = new Mock<ILayer>();
      var events = ListeningQueue();

      layers.Setup(x => x[It.IsAny<string>()])
        .Returns(layer.Object);

      var entity = new Entity(events.Object);

      Assert.True(entity.Add(new PositionAddon(vector)));
      Assert.True(entity.MatchKey(KeyHelper.Create<PositionAddon>()));

      var pa = entity.GetAddon<PositionAddon>();
      pa.Position = vector * 2;
      Assert.True(entity.Update(pa));
      events.Verify(x => x.DispatchEvent(It.IsAny<UpdateAddonEvent>(), entity));

      pa = entity.GetAddon<PositionAddon>();
      Assert.Equal(vector * 2, pa.Position);

      var sa = new SizeAddon(10, 10);
      Assert.False(entity.Update(sa));
    }

    [Fact]
    public void UpsertAddon()
    {
      var vector = new Vector2(15, 10);
      var layers = new Mock<ILayers>();
      var layer = new Mock<ILayer>();
      var events = ListeningQueue();

      layers.Setup(x => x[It.IsAny<string>()])
        .Returns(layer.Object);

      var entity = new Entity(events.Object);

      Assert.True(entity.Add(new PositionAddon(vector)));
      events.Verify(x => x.DispatchEvent(It.IsAny<AddAddonEvent>(), entity));
      Assert.True(entity.MatchKey(KeyHelper.Create<PositionAddon>()));
      Assert.False(entity.MatchKey(KeyHelper.Create<DebugAddon>()));

      var pa = entity.GetAddon<PositionAddon>();
      Assert.Equal(vector, pa.Position);

      pa.Position = vector * 2;
      Assert.False(entity.Upsert(pa)); // Updated an existing addon
      events.Verify(x => x.DispatchEvent(It.IsAny<UpdateAddonEvent>(), entity));

      pa = entity.GetAddon<PositionAddon>();
      Assert.Equal(vector * 2, pa.Position);

      Assert.True(entity.Upsert(new SizeAddon(10, 5))); // Added a new addon
      var sa = entity.GetAddon<SizeAddon>();
      Assert.Equal(10, sa.Size.Width);
      Assert.Equal(5, sa.Size.Height);
    }

    [Fact]
    public void GetAddons()
    {
      var vector = new Vector2(15, 10);
      var layers = new Mock<ILayers>();
      var events = ListeningQueue();

      var entity = new Entity(events.Object);

      Assert.True(entity.Add(new PositionAddon(vector)));
      Assert.True(entity.Add(new DebugAddon(KeyHelper.Create<PositionAddon>())));
      Assert.True(entity.Add(new VelocityAddon()));

      var count = 0;
      var addons = entity.GetAddons(KeyHelper.Create<PositionAddon, DebugAddon>());
      foreach (var addon in addons)
      {
        if (addon is PositionAddon pa)
        {
          Assert.Equal(vector, pa.Position);
          count++;
        }
        if (addon is DebugAddon da)
        {
          Assert.Equal(KeyHelper.Create<PositionAddon>(), da.KeyIdentifier);
          count++;
        }
      }
      Assert.Equal(2, count);
    }

    [Fact]
    public void TryGetAddon()
    {
      var vector = new Vector2(15, 10);
      var layers = new Mock<ILayers>();
      var events = ListeningQueue();

      var entity = new Entity(events.Object);

      Assert.True(entity.Add(new PositionAddon(vector)));

      Assert.True(entity.TryGetAddon<PositionAddon>(out var pa));
      Assert.Equal(vector, pa.Position);
      Assert.False(entity.TryGetAddon<DebugAddon>(out var da));
    }

    [Fact]
    public void AddonsArePassedByValue()
    {
      var events = ListeningQueue();
      var entity = new Entity(events.Object);
      var start = new Vector2(1, 1);

      var original = new PositionAddon(start);
      Assert.True(entity.Add(original));

      // Changing the struct that was added does not change the entity
      original.Position = new Vector2(9, 9);
      Assert.Equal(start, entity.GetAddon<PositionAddon>().Position);

      // Changing a fetched addon without calling update does not change the entity
      var fetched = entity.GetAddon<PositionAddon>();
      fetched.Position = new Vector2(2, 2);
      Assert.Equal(start, entity.GetAddon<PositionAddon>().Position);

      Assert.True(entity.TryGetAddon<PositionAddon>(out var tried));
      tried.Position = new Vector2(3, 3);
      Assert.Equal(start, entity.GetAddon<PositionAddon>().Position);

      // Only an explicit update changes the entity
      Assert.True(entity.Update(fetched));
      Assert.Equal(new Vector2(2, 2), entity.GetAddon<PositionAddon>().Position);

      // Changing the struct after update does not leak into the entity either
      fetched.Position = new Vector2(4, 4);
      Assert.Equal(new Vector2(2, 2), entity.GetAddon<PositionAddon>().Position);
    }

    [Fact]
    public void AddonsHandedOutAreSnapshots()
    {
      var updateEvents = new List<UpdateAddonEvent>();
      var removeEvents = new List<RemoveAddonEvent>();
      var events = ListeningQueue();
      events.Setup(x => x.DispatchEvent(It.IsAny<UpdateAddonEvent>(), It.IsAny<object?>()))
        .Callback<UpdateAddonEvent, object?>((evt, _) => updateEvents.Add(evt));
      events.Setup(x => x.DispatchEvent(It.IsAny<RemoveAddonEvent>(), It.IsAny<object?>()))
        .Callback<RemoveAddonEvent, object?>((evt, _) => removeEvents.Add(evt));

      var entity = new Entity(events.Object);
      entity.Add(new PositionAddon(new Vector2(1, 1)));

      // Addons from GetAddons do not follow later updates
      var listed = entity.GetAddons(KeyHelper.Create<PositionAddon>()).Single();
      entity.Update(new PositionAddon(new Vector2(2, 2)));
      Assert.Equal(new Vector2(1, 1), ((PositionAddon)listed).Position);

      // Queued update events keep the value they were sent with
      entity.Update(new PositionAddon(new Vector2(3, 3)));
      Assert.Equal(new Vector2(2, 2), ((PositionAddon)updateEvents[0].Addon).Position);
      Assert.Equal(new Vector2(3, 3), ((PositionAddon)updateEvents[1].Addon).Position);

      // Remove events carry the last value
      entity.Remove<PositionAddon>();
      Assert.Equal(new Vector2(3, 3), ((PositionAddon)removeEvents.Single().Addon).Position);
    }

    [Fact]
    public void Contains()
    {
      var layers = new Mock<ILayers>();
      var events = ListeningQueue();

      var entity = new Entity(events.Object);

      Assert.True(entity.Add(new BoundsAddon(10, 10, 10, 10)));
      Assert.True(entity.Add(new ColorAddon(Color.Red)));
      Assert.True(entity.Add(new DebugAddon(KeyHelper.Create<BoundsAddon>())));
      Assert.True(entity.Add(new FrameAddon(1, 1, 1)));
      Assert.True(entity.Add(new PositionAddon(Vector2.Zero)));
      Assert.True(entity.Add(new SizeAddon(10, 10)));
      Assert.True(entity.Add(new SpriteEffectsAddon(SpriteEffects.None)));
      Assert.True(entity.Add(new SpriteSheetAddon(10, 10)));
      Assert.True(entity.Add(new VelocityAddon(Vector2.Zero)));

      Assert.True(entity.Contains<BoundsAddon>());
      Assert.True(entity.Contains<BoundsAddon, ColorAddon>());
      Assert.True(entity.Contains<BoundsAddon, ColorAddon, DebugAddon>());
      Assert.True(entity.Contains<BoundsAddon, ColorAddon, DebugAddon, FrameAddon>());
      Assert.True(entity.Contains<BoundsAddon, ColorAddon, DebugAddon, FrameAddon, PositionAddon>());
      Assert.True(entity.Contains<BoundsAddon, ColorAddon, DebugAddon, FrameAddon, PositionAddon, SizeAddon>());
      Assert.True(entity.Contains<BoundsAddon, ColorAddon, DebugAddon, FrameAddon, PositionAddon, SizeAddon, SpriteEffectsAddon>());
      Assert.True(entity.Contains<BoundsAddon, ColorAddon, DebugAddon, FrameAddon, PositionAddon, SizeAddon, SpriteEffectsAddon, SpriteSheetAddon>());
      Assert.True(entity.Contains<BoundsAddon, ColorAddon, DebugAddon, FrameAddon, PositionAddon, SizeAddon, SpriteEffectsAddon, SpriteSheetAddon, VelocityAddon>());
      Assert.False(entity.Contains<BoundsAddon, ColorAddon, DebugAddon, FrameAddon, PositionAddon, SizeAddon, SpriteEffectsAddon, SpriteSheetAddon, VelocityAddon, TextureAddon>());
    }

    [Fact]
    public void GetAddonForAMissingAddonReturnsDefaultAndWarnsOnceInDebugBuilds()
    {
      var warnings = new List<string>();
      var original = Entity.MissingAddonWarning;
      Entity.MissingAddonWarning = warnings.Add;
      try
      {
        var entity = new Entity(new Mock<IEventQueue>().Object) { Id = 42 };
        entity.Add(new PositionAddon(Vector2.Zero));

        Assert.Equal(default, entity.GetAddon<SizeAddon>());
        Assert.Equal(default, entity.GetAddon<SizeAddon>());
        entity.GetAddon<PositionAddon>();
        Assert.False(entity.TryGetAddon<SizeAddon>(out _));

#if DEBUG
        var warning = Assert.Single(warnings);
        Assert.Contains("42", warning);
        Assert.Contains(nameof(SizeAddon), warning);
#else
        Assert.Empty(warnings);
#endif
      }
      finally
      {
        Entity.MissingAddonWarning = original;
      }
    }

    [Fact]
    public void AddonEventsAreNotCreatedWithoutListeners()
    {
      var events = new Mock<IEventQueue>();
      var entity = new Entity(events.Object);

      entity.Add(new PositionAddon(Vector2.Zero));
      entity.Update(new PositionAddon(Vector2.One));
      entity.Remove<PositionAddon>();

      events.Verify(x => x.DispatchEvent(It.IsAny<AddAddonEvent>(), It.IsAny<object?>()), Times.Never());
      events.Verify(x => x.DispatchEvent(It.IsAny<UpdateAddonEvent>(), It.IsAny<object?>()), Times.Never());
      events.Verify(x => x.DispatchEvent(It.IsAny<RemoveAddonEvent>(), It.IsAny<object?>()), Times.Never());
    }

    [Fact]
    public void ReadingAndUpdatingAddonsDoesNotAllocateWithoutListeners()
    {
      // A real queue, a mocked one allocates on every call
      var queue = new ServiceCollection()
        .AddSingleton<BlueJay.Core.Interfaces.IDeltaService>(new BlueJay.Core.DeltaService())
        .AddBlueJayEvents()
        .BuildServiceProvider()
        .CreateScope()
        .ServiceProvider
        .GetRequiredService<IEventQueue>();
      var entity = new Entity(queue);
      entity.Add(new PositionAddon(Vector2.Zero));
      entity.Add(new SizeAddon(1, 1));

      // Warm up so first call JIT work is not counted
      entity.Update(entity.GetAddon<PositionAddon>());
      entity.TryGetAddon<SizeAddon>(out _);

      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var i = 0; i < 100; ++i)
      {
        var pa = entity.GetAddon<PositionAddon>();
        pa.Position += Vector2.One;
        entity.Update(pa);
        entity.TryGetAddon<SizeAddon>(out _);
      }
      Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void LookupsStayCorrectAfterRemovingAddonsFromTheMiddle()
    {
      var entity = new Entity(new Mock<IEventQueue>().Object);
      entity.Add(new PositionAddon(new Vector2(1, 1)));
      entity.Add(new SizeAddon(2, 2));
      entity.Add(new ColorAddon(Color.Red));
      entity.Add(new VelocityAddon(new Vector2(4, 4)));

      Assert.True(entity.Remove<SizeAddon>());
      Assert.True(entity.Remove<PositionAddon>());

      Assert.False(entity.TryGetAddon<SizeAddon>(out _));
      Assert.False(entity.TryGetAddon<PositionAddon>(out _));
      Assert.Equal(Color.Red, entity.GetAddon<ColorAddon>().Color);
      Assert.Equal(new Vector2(4, 4), entity.GetAddon<VelocityAddon>().Velocity);
      Assert.True(entity.Contains<ColorAddon, VelocityAddon>());
      Assert.False(entity.Contains<SizeAddon>());

      // Adding back after removal reuses the freed slots correctly
      Assert.True(entity.Add(new SizeAddon(9, 9)));
      Assert.Equal(9, entity.GetAddon<SizeAddon>().Size.Width);
      Assert.Equal(Color.Red, entity.GetAddon<ColorAddon>().Color);
      Assert.Equal(3, entity.GetAddons(KeyHelper.Create<ColorAddon, VelocityAddon, SizeAddon>()).Count());
    }

    [Fact]
    public void ManyAddonsGrowStorage()
    {
      var entity = new Entity(new Mock<IEventQueue>().Object);
      entity.Add(new PositionAddon(Vector2.One));
      entity.Add(new SizeAddon(1, 1));
      entity.Add(new ColorAddon(Color.Blue));
      entity.Add(new BoundsAddon(0, 0, 1, 1));
      entity.Add(new DebugAddon());
      entity.Add(new FrameAddon(1, 1));
      entity.Add(new SpriteEffectsAddon());
      entity.Add(new VelocityAddon(Vector2.One));
      entity.Add(new SpriteSheetAddon(1, 1));

      Assert.Equal(Vector2.One, entity.GetAddon<PositionAddon>().Position);
      Assert.Equal(Color.Blue, entity.GetAddon<ColorAddon>().Color);
      Assert.True(entity.TryGetAddon<SpriteSheetAddon>(out _));
    }

    [Fact]
    public void ChangingActiveRaisesAnEventRightAwayWhenListenedFor()
    {
      var events = new Mock<IEventQueue>();
      events.Setup(x => x.HasListeners<ActiveChangeEvent>()).Returns(true);
      var entity = new Entity(events.Object);

      entity.Active = true; // Already active, nothing changes
      events.Verify(x => x.DispatchEventNow(It.IsAny<ActiveChangeEvent>(), It.IsAny<object?>()), Times.Never);

      entity.Active = false;
      events.Verify(x => x.DispatchEventNow(It.Is<ActiveChangeEvent>(e => !e.Active), entity), Times.Once);
      Assert.False(entity.Active);
    }

    [Fact]
    public void ChangingActiveRaisesNothingWithoutListeners()
    {
      var events = new Mock<IEventQueue>();
      var entity = new Entity(events.Object);

      entity.Active = false;

      events.Verify(x => x.DispatchEventNow(It.IsAny<ActiveChangeEvent>(), It.IsAny<object?>()), Times.Never);
      Assert.False(entity.Active);
    }
  }
}