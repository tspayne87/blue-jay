using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Moq;

namespace BlueJay.Component.System.Test
{
  /// <summary>
  /// Tests for adding, removing, moving and clearing entities, including while a query is walking them
  /// </summary>
  [Collection("KeyHelper Tests")]
  public class StructuralChangeTests
  {
    private readonly IServiceProvider _provider;

    public StructuralChangeTests()
    {
      KeyHelper.SetNext(AddonKey.One);

      _provider = new ServiceCollection()
        .AddSingleton(new Mock<IEventQueue>().Object)
        .AddBlueJaySystem()
        .BuildServiceProvider()
        .CreateScope()
        .ServiceProvider;
    }

    /// <summary>
    /// Entity that counts how many times it was disposed
    /// </summary>
    private class TrackedEntity : Entity
    {
      public int DisposeCount { get; private set; }

      public TrackedEntity(IEventQueue eventQueue) : base(eventQueue) { }

      public override void Dispose() => ++DisposeCount;
    }

    private TrackedEntity Add(long id, string layer = "")
    {
      var entity = new TrackedEntity(_provider.GetRequiredService<IEventQueue>()) { Id = id };
      entity.Add(new PositionAddon(Vector2.Zero));
      _provider.AddEntity(entity, layer);
      return entity;
    }

    private List<long> Ids(string? layer = null)
    {
      IQuery query = _provider.GetRequiredService<IQuery<PositionAddon>>();
      if (layer != null) query = query.WhereLayer(layer);

      var ids = new List<long>();
      foreach (var entity in query)
        ids.Add(entity.Id);
      return ids;
    }

    [Fact]
    public void RemovingTheCurrentEntityDuringAQueryDoesNotSkipTheNextOne()
    {
      for (var i = 1; i <= 5; ++i) Add(i);

      var visited = new List<long>();
      foreach (var entity in _provider.GetRequiredService<IQuery<PositionAddon>>())
      {
        visited.Add(entity.Id);
        if (entity.Id % 2 == 0)
          _provider.RemoveEntity(entity);
      }

      Assert.Equal(new long[] { 1, 2, 3, 4, 5 }, visited);
      Assert.Equal(new long[] { 1, 3, 5 }, Ids());
    }

    [Fact]
    public void RemovingALaterEntityDuringAQueryStopsItFromBeingVisited()
    {
      var entities = Enumerable.Range(1, 4).Select(i => Add(i)).ToArray();

      var visited = new List<long>();
      foreach (var entity in _provider.GetRequiredService<IQuery<PositionAddon>>())
      {
        visited.Add(entity.Id);
        if (entity.Id == 1)
          _provider.RemoveEntity(entities[2]);
      }

      Assert.Equal(new long[] { 1, 2, 4 }, visited);
    }

    [Fact]
    public void NestedQueriesOverTheSameLayerSeeRemovalsWithoutSkipping()
    {
      for (var i = 1; i <= 4; ++i) Add(i);

      var outer = new List<long>();
      foreach (var a in _provider.GetRequiredService<IQuery<PositionAddon>>())
      {
        outer.Add(a.Id);
        foreach (var b in _provider.GetRequiredService<IQuery<PositionAddon>>())
        {
          if (b.Id == a.Id + 1)
            _provider.RemoveEntity(b);
        }
      }

      // 1 removes 2, 3 removes 4
      Assert.Equal(new long[] { 1, 3 }, outer);
      Assert.Equal(new long[] { 1, 3 }, Ids());
    }

    [Fact]
    public void LayerCountAndIndexerIgnoreEntitiesRemovedDuringAQuery()
    {
      for (var i = 1; i <= 3; ++i) Add(i);
      var layer = _provider.GetRequiredService<ILayers>()[string.Empty]!;

      foreach (var entity in _provider.GetRequiredService<IQuery<PositionAddon>>())
      {
        if (entity.Id == 1)
        {
          _provider.RemoveEntity(entity);
          Assert.Equal(2, layer.Count);
          Assert.Equal(2, layer[0]!.Id);
          Assert.Equal(new long[] { 2, 3 }, layer.Select(x => x.Id));
        }
      }

      Assert.Equal(2, layer.Count);
      Assert.Equal(new long[] { 2, 3 }, layer.Select(x => x.Id));
    }

    [Fact]
    public void MoveEntityChangesLayerAndCanStillBeRemoved()
    {
      var entity = Add(1, "a");
      Add(2, "a");

      _provider.MoveEntity(entity, "b", 5);

      Assert.Equal("b", entity.Layer);
      Assert.Equal(new long[] { 2 }, Ids("a"));
      Assert.Equal(new long[] { 1 }, Ids("b"));
      Assert.Equal(5, _provider.GetRequiredService<ILayers>()["b"]!.Weight);

      _provider.RemoveEntity(entity);
      Assert.Empty(Ids("b"));
      Assert.Equal(1, entity.DisposeCount);
    }

    [Fact]
    public void AddingAnEntityThatIsAlreadyInALayerMovesIt()
    {
      var entity = Add(1, "a");
      _provider.AddEntity(entity, "b");

      Assert.Empty(Ids("a"));
      Assert.Equal(new long[] { 1 }, Ids("b"));
    }

    [Fact]
    public void ClearEntitiesDisposesEveryEntity()
    {
      var a = Add(1, "a");
      var b = Add(2, "b");

      _provider.ClearEntities();

      Assert.Empty(Ids());
      Assert.Equal(1, a.DisposeCount);
      Assert.Equal(1, b.DisposeCount);
    }

    [Fact]
    public void ClearEntitiesForOneLayerOnlyDisposesThatLayer()
    {
      var a = Add(1, "a");
      var b = Add(2, "b");

      _provider.ClearEntities("a");

      Assert.Equal(new long[] { 2 }, Ids());
      Assert.Equal(1, a.DisposeCount);
      Assert.Equal(0, b.DisposeCount);

      // A cleared entity is no longer tracked, so removing it again is a no-op
      _provider.RemoveEntity(a);
      Assert.Equal(1, a.DisposeCount);
    }

    [Fact]
    public void RemovingAnEntityTwiceOnlyDisposesItOnce()
    {
      var a = Add(1);
      _provider.RemoveEntity(a);
      _provider.RemoveEntity(a);
      Assert.Equal(1, a.DisposeCount);
    }
  }
}
