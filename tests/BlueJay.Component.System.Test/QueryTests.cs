using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events.Interfaces;
using Microsoft.Xna.Framework;
using Moq;

namespace BlueJay.Component.System.Test
{
  [Collection("KeyHelper Tests")]
  public class QueryTests
  {
    private readonly Layers _layers;
    private readonly IEventQueue _events;

    public QueryTests()
    {
      KeyHelper.SetNext(AddonKey.One);

      var serviceMock = new Mock<IServiceProvider>();
      serviceMock.Setup(x => x.GetService(typeof(IServiceProvider)))
        .Returns(serviceMock.Object);

      _events = new Mock<IEventQueue>().Object;
      _layers = new Layers(serviceMock.Object, _events);
    }

    private Entity AddEntity(string layer, int layerWeight, long id, bool position = true, bool velocity = false, bool active = true)
    {
      var entity = new Entity(_events) { Id = id, Layer = layer, Active = active };
      if (position) entity.Add(new PositionAddon(Vector2.Zero));
      if (velocity) entity.Add(new VelocityAddon(Vector2.One));
      _layers.Add(entity, layer, layerWeight);
      return entity;
    }

    private static List<long> Ids(IQuery query)
    {
      var ids = new List<long>();
      foreach (var entity in query) // Binds to the struct enumerator
        ids.Add(entity.Id);
      return ids;
    }

    [Fact]
    public void MatchesKeyInLayerWeightOrder()
    {
      AddEntity("late", 10, 1, velocity: true);
      AddEntity("early", 0, 2, velocity: true);
      AddEntity("early", 0, 3, velocity: false);
      AddEntity("late", 10, 4, position: false, velocity: true);

      Assert.Equal(new long[] { 2, 3, 1 }, Ids(new Query<PositionAddon>(_layers)));
      Assert.Equal(new long[] { 2, 1 }, Ids(new Query<PositionAddon, VelocityAddon>(_layers)));
      Assert.Equal(new long[] { 2, 1, 4 }, Ids(new Query<VelocityAddon>(_layers)));
      Assert.Equal(new long[] { 2, 3, 1, 4 }, Ids(new AllQuery(_layers)));
    }

    [Fact]
    public void FiltersLayers()
    {
      AddEntity("a", 0, 1);
      AddEntity("b", 1, 2);
      AddEntity("c", 2, 3);

      IQuery query = new Query<PositionAddon>(_layers);
      Assert.Equal(new long[] { 2 }, Ids(query.WhereLayer("b")));
      Assert.Equal(new long[] { 1, 3 }, Ids(query.WhereLayer("a").WhereLayer("c")));
      Assert.Equal(new long[] { 1, 3 }, Ids(query.ExcludeLayer("b")));
      Assert.Equal(new long[] { 3 }, Ids(query.WhereLayer("a", "c").ExcludeLayer("a")));
      Assert.Empty(Ids(query.WhereLayer("missing")));
    }

    [Fact]
    public void InactiveEntities()
    {
      AddEntity("", 0, 1);
      AddEntity("", 0, 2, active: false);

      IQuery query = new Query<PositionAddon>(_layers);
      Assert.Equal(new long[] { 1 }, Ids(query));
      Assert.Equal(new long[] { 1, 2 }, Ids(query.IncludeInactive()));
    }

    [Fact]
    public void SkipsEmptyLayers()
    {
      _layers.Add("empty-first", -1);
      AddEntity("a", 0, 1);
      _layers.Add("empty-middle", 1);
      AddEntity("b", 2, 2);
      _layers.Add("empty-last", 3);

      Assert.Equal(new long[] { 1, 2 }, Ids(new Query<PositionAddon>(_layers)));
      Assert.Empty(Ids(new Query<PositionAddon>(_layers).WhereLayer("empty-middle")));
    }

    [Fact]
    public void EmptyCollection()
    {
      Assert.Empty(Ids(new Query<PositionAddon>(_layers)));
      Assert.Empty(Ids(new AllQuery(_layers)));
    }

    [Fact]
    public void SeesLayersAndEntitiesAddedLater()
    {
      var query = new Query<PositionAddon>(_layers).ExcludeLayer("hidden");
      Assert.Empty(Ids(query));

      AddEntity("a", 5, 1);
      Assert.Equal(new long[] { 1 }, Ids(query));

      AddEntity("b", 0, 2);
      AddEntity("hidden", 0, 3);
      AddEntity("a", 5, 4);
      Assert.Equal(new long[] { 2, 1, 4 }, Ids(query));
    }

    [Fact]
    public void SeesAddonChanges()
    {
      var entity = AddEntity("", 0, 1, position: false);
      var query = new Query<PositionAddon>(_layers);
      Assert.Empty(Ids(query));

      entity.Add(new PositionAddon(Vector2.One));
      Assert.Equal(new long[] { 1 }, Ids(query));

      entity.Remove<PositionAddon>();
      Assert.Empty(Ids(query));
    }

    [Fact]
    public void RemoveAndClear()
    {
      var one = AddEntity("a", 0, 1);
      AddEntity("a", 0, 2);
      AddEntity("b", 1, 3);
      var query = new Query<PositionAddon>(_layers);

      _layers.Remove(one);
      Assert.Equal(new long[] { 2, 3 }, Ids(query));

      _layers.Clear();
      Assert.Empty(Ids(query));
      Assert.Empty(_layers["a"]!);
      Assert.Empty(_layers["b"]!);
    }

    [Fact]
    public void ResetRestartsWithSameFilters()
    {
      AddEntity("a", 0, 1);
      AddEntity("b", 1, 2);

      var enumerator = new Query<PositionAddon>(_layers).WhereLayer("b").GetEnumerator();
      Assert.True(enumerator.MoveNext());
      Assert.Equal(2, enumerator.Current.Id);
      Assert.False(enumerator.MoveNext());

      enumerator.Reset();
      Assert.True(enumerator.MoveNext());
      Assert.Equal(2, enumerator.Current.Id);
      Assert.False(enumerator.MoveNext());
    }

    [Fact]
    public void WorksWithLinq()
    {
      AddEntity("a", 0, 1);
      AddEntity("a", 0, 2);
      AddEntity("b", 1, 3);

      IQuery query = new Query<PositionAddon>(_layers);
      Assert.Equal(new long[] { 3, 2, 1 }, query.Reverse().Select(x => x.Id));
      Assert.Equal(3, query.Count());
    }

    [Fact]
    public void LayerSortByEntityWeight()
    {
      var one = AddEntity("a", 0, 1);
      var two = AddEntity("a", 0, 2);
      var three = AddEntity("a", 0, 3);
      one.Weight = 3;
      two.Weight = 1;
      three.Weight = 2;

      _layers["a"]!.UpdateSort();
      Assert.Equal(new long[] { 2, 3, 1 }, Ids(new Query<PositionAddon>(_layers)));
    }

    [Fact]
    public void UpdateWritesInPlace()
    {
      var entity = AddEntity("", 0, 1);
      Assert.True(entity.Update(new PositionAddon(new Vector2(4, 5))));
      Assert.Equal(new Vector2(4, 5), entity.GetAddon<PositionAddon>().Position);
      Assert.True(entity.TryGetAddon<PositionAddon>(out var pa));
      Assert.Equal(new Vector2(4, 5), pa.Position);
    }
  }
}
