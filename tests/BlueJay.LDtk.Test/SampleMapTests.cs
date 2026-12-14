using System.Text.Json;
using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using BlueJay.Events.Interfaces;
using BlueJay.LDtk.Data;
using BlueJay.LDtk.Events;
using BlueJay.LDtk.Fields;
using BlueJay.Utils;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Moq;

namespace BlueJay.LDtk.Test
{
  /// <summary>
  /// Loads the sample app's map, a single world project with one level, three layers and two entities that between them
  /// use every field type
  /// </summary>
  public class SampleMapTests
  {
    /// <summary>
    /// The events the service queued, in order
    /// </summary>
    private readonly List<object> _events = new List<object>();

    /// <summary>
    /// The texture asset names that were loaded
    /// </summary>
    private readonly List<string> _textures = new List<string>();

    private readonly LDtkService _service;

    public SampleMapTests()
    {
      var project = JsonSerializer.Deserialize<LDtkObject>(File.ReadAllText("SampleMap.ldtk"), Converter.Settings)!;

      var content = new Mock<IContentManagerContainer>();
      content.Setup(x => x.Load<LDtkObject>(It.IsAny<string>())).Returns(project);
      content.Setup(x => x.Load<ITexture2DContainer>(It.IsAny<string>()))
        .Callback<string>(_textures.Add)
        .Returns(() => new Mock<ITexture2DContainer>().Object);

      var queue = new Mock<IEventQueue>();
      queue.Setup(x => x.DispatchEvent(It.IsAny<It.IsAnyType>(), It.IsAny<object?>()))
        .Callback(new InvocationAction(x => _events.Add(x.Arguments[0])));

      _service = new LDtkService(queue.Object, content.Object, Mock.Of<IGraphicsDeviceContainer>(), Mock.Of<ISpriteBatchContainer>());
    }

    private static ILDtkEntityInstance EntityWithValues(IReadOnlyList<ILDtkWorld> worlds)
      => worlds[0].Levels.Single().GetLayerByIdentifier("Entities")!.Entities.Single(x => x.Iid == "c5b9b4a0-3740-11f0-ad6d-85200cad2dc7");

    private static T FieldAt<T>(ILDtkEntityInstance entity, int index) where T : Field
      => Assert.IsType<T>(entity.Fields.ElementAt(index));

    [Fact]
    public void ASingleWorldProjectLoadsAsOneWorld()
    {
      var worlds = _service.LoadFile("SampleMap");

      var world = Assert.Single(worlds);
      Assert.Equal("World", world.Identifier);
      var level = Assert.Single(world.Levels);
      Assert.Equal("Level_0", level.Identifier);
      Assert.Same(level, world.GetLevelByIdentifier("Level_0"));
      Assert.Equal(["Entities", "DungeonPainter", "DungeonLayer"], level.Layers.Select(x => x.Identifier));
      Assert.Equal([LayerType.Entities, LayerType.AutoLayer, LayerType.IntGrid], level.Layers.Select(x => x.InstanceType));
    }

    [Fact]
    public void EventsAreQueuedForEverythingBottomLayerFirst()
    {
      _service.LoadFile("SampleMap");

      Assert.Collection(_events,
        x => Assert.IsType<LDtkLoadWorldEvent>(x),
        x => Assert.IsType<LDtkLoadLevelEvent>(x),
        x => Assert.Equal("DungeonLayer", Assert.IsType<LDtkLoadLayerEvent>(x).Layer.Identifier),
        x => Assert.Equal("DungeonPainter", Assert.IsType<LDtkLoadLayerEvent>(x).Layer.Identifier),
        x => Assert.Equal("Entities", Assert.IsType<LDtkLoadLayerEvent>(x).Layer.Identifier),
        x => Assert.Equal("Entity", Assert.IsType<LDtkLoadEntityEvent>(x).Entity.Identifier),
        x => Assert.Equal("Entity", Assert.IsType<LDtkLoadEntityEvent>(x).Entity.Identifier));
    }

    [Fact]
    public void EveryFieldTypeIsRead()
    {
      var entity = EntityWithValues(_service.LoadFile("SampleMap"));

      Assert.Equal(11, entity.Fields.Count());
      Assert.Equal(15, FieldAt<IntegerField>(entity, 0).Value);
      Assert.Equal(15.9f, FieldAt<FloatField>(entity, 1).Value);
      Assert.True(FieldAt<BooleanField>(entity, 2).Value);
      Assert.Equal("Hello World", FieldAt<StringField>(entity, 3).Value);
      Assert.Equal("How\nGoes\nIt\nOver\nHere", FieldAt<StringField>(entity, 4).Value);
      Assert.Equal(new Color(0x11, 0x67, 0xCD), FieldAt<ColorField>(entity, 5).Value);

      var door = FieldAt<EnumField>(entity, 6);
      Assert.Equal("WoodenDoor", door.Enum);
      Assert.Equal("Doors", door.EnumType);

      Assert.Equal("BlueJay_Logo.png", FieldAt<FilePathField>(entity, 7).Path);

      var tile = FieldAt<TileField>(entity, 8);
      Assert.Equal(new Rectangle(64, 96, 16, 16), tile.SourceRectangle);
      Assert.Contains("dungeon_tiles", _textures);

      Assert.Equal(new Point(6, 12), FieldAt<PointField>(entity, 10).Value);
    }

    [Fact]
    public void AnEntityHasItsTopLeftPositionAndSize()
    {
      var entity = EntityWithValues(_service.LoadFile("SampleMap"));

      // Saved at [32, 96] with a top left pivot
      Assert.Equal(new Point(32, 96), entity.Position);
      Assert.Equal(new Point(16, 16), entity.Size);
    }

    [Fact]
    public void AnEntityPositionIsMovedBackByItsPivot()
    {
      var root = new LDtkObject() { Iid = "root", Levels = [], Defs = new Definitions() { Enums = [], Tilesets = [] } };
      var project = new LDtkProject(root, "SampleMap", Mock.Of<IContentManagerContainer>(), Mock.Of<IGraphicsDeviceContainer>(), Mock.Of<ISpriteBatchContainer>());
      var level = new LDtkLevel(project, new LDtkWorld(project, new World() { Iid = "w", Levels = [] }), new Level() { Iid = "l", LayerInstances = [] });
      var layer = new LDtkLayerInstance(project, level, new LayerInstance() { Iid = "e", Type = "Entities", EntityInstances = [] });
      var entity = new LDtkEntityInstance(project, layer, new EntityInstance() { Iid = "x", Px = [40, 50], Pivot = [0.5, 1], Width = 16, Height = 32 });

      Assert.Equal(new Point(32, 18), entity.Position);
    }

    [Fact]
    public void ALevelHasItsBackgroundColor()
    {
      var level = _service.LoadFile("SampleMap")[0].Levels.Single();

      // The project's default, the level sets none of its own
      Assert.Equal(new Color(0x69, 0x6A, 0x79), level.BackgroundColor);
    }

    [Fact]
    public void AnEntityHasTheTileLDtkShowsForIt()
    {
      var entity = EntityWithValues(_service.LoadFile("SampleMap"));

      var tile = entity.Tile;

      Assert.NotNull(tile);
      Assert.Equal(new Rectangle(64, 96, 16, 16), tile.SourceRectangle);
      Assert.Equal(["dungeon_tiles"], _textures);
      Assert.Same(tile, entity.Tile);
    }

    [Fact]
    public void AnEntityShownAsAShapeHasNoTile()
    {
      var root = new LDtkObject() { Iid = "root", Levels = [], Defs = new Definitions() { Enums = [], Tilesets = [] } };
      var project = new LDtkProject(root, "SampleMap", Mock.Of<IContentManagerContainer>(), Mock.Of<IGraphicsDeviceContainer>(), Mock.Of<ISpriteBatchContainer>());
      var level = new LDtkLevel(project, new LDtkWorld(project, new World() { Iid = "w", Levels = [] }), new Level() { Iid = "l", LayerInstances = [] });
      var layer = new LDtkLayerInstance(project, level, new LayerInstance() { Iid = "e", Type = "Entities", EntityInstances = [] });

      Assert.Null(new LDtkEntityInstance(project, layer, new EntityInstance() { Iid = "x" }).Tile);
      Assert.Equal(Color.Transparent, level.BackgroundColor);
    }

    [Fact]
    public void AnEntityReferenceFindsTheEntityAndWhereItIs()
    {
      var worlds = _service.LoadFile("SampleMap");
      var reference = FieldAt<EntityRefField>(EntityWithValues(worlds), 9);

      Assert.Equal("00f595c0-3740-11f0-ad6d-e5076e7be662", reference.Entity?.Iid);
      Assert.Equal("Entities", reference.Layer?.Identifier);
      Assert.Equal("Level_0", reference.Level?.Identifier);
      Assert.Same(worlds[0], reference.World);
    }

    [Fact]
    public void FieldsWithoutAValueAreNullFields()
    {
      var worlds = _service.LoadFile("SampleMap");
      var entity = worlds[0].Levels.Single().GetLayerByIdentifier("Entities")!.Entities.Single(x => x.Iid == "00f595c0-3740-11f0-ad6d-e5076e7be662");

      Assert.Equal("String", FieldAt<NullField>(entity, 3).Type);
      Assert.Equal("FilePath", FieldAt<NullField>(entity, 7).Type);
      Assert.Equal("Point", FieldAt<NullField>(entity, 10).Type);
      Assert.Equal("DoorOpen", FieldAt<EnumField>(entity, 6).Enum);
      Assert.Equal(0, FieldAt<IntegerField>(entity, 0).Value);
    }

    [Fact]
    public void AnIntGridLayerGivesItsValues()
    {
      var layer = _service.LoadFile("SampleMap")[0].Levels.Single().GetLayerByIdentifier("DungeonLayer")!;

      var grid = layer.CreateIntGrid();

      Assert.Equal(16, grid.Width);
      Assert.Equal(16, grid.Height);
      Assert.Equal(16, grid.CellSize);
      Assert.Equal(256, grid.Grid.Length);
    }

    [Fact]
    public void ArrayFieldsReadEachItem()
    {
      var root = new LDtkObject() { Iid = "root", Levels = [], Defs = new Definitions() { Enums = [], Tilesets = [] } };
      var project = new LDtkProject(root, "SampleMap", Mock.Of<IContentManagerContainer>(), Mock.Of<IGraphicsDeviceContainer>(), Mock.Of<ISpriteBatchContainer>());
      var field = new FieldInstance() { Identifier = "Scores", Type = "Array<Int>", Value = JsonDocument.Parse("[1, null, 3]").RootElement };

      var array = Assert.IsType<ArrayField>(FieldReader.Read(project, field));

      Assert.Equal("Int", array.ItemType);
      Assert.Collection(array.Items,
        x => Assert.Equal(1, Assert.IsType<IntegerField>(x).Value),
        x => Assert.IsType<NullField>(x),
        x => Assert.Equal(3, Assert.IsType<IntegerField>(x).Value));
    }

    [Theory]
    [InlineData("SampleMap", "dungeon_tiles.png", "dungeon_tiles")]
    [InlineData("Maps/World", "../Tiles/dungeon.png", "Tiles/dungeon")]
    [InlineData("Maps/World", "./tiles/my.tiles.png", "Maps/tiles/my.tiles")]
    [InlineData("Maps\\World", "tiles\\dungeon.png", "Maps/tiles/dungeon")]
    public void AssetPathsAreRelativeToTheProject(string projectAsset, string relativePath, string expected)
    {
      var root = new LDtkObject() { Iid = "root", Levels = [], Defs = new Definitions() { Enums = [], Tilesets = [] } };
      var project = new LDtkProject(root, projectAsset, Mock.Of<IContentManagerContainer>(), Mock.Of<IGraphicsDeviceContainer>(), Mock.Of<ISpriteBatchContainer>());

      Assert.Equal(expected, project.AssetName(relativePath));
    }

    [Fact]
    public void TheServiceIsScopedToEachView()
    {
      var services = new ServiceCollection()
        .AddSingleton(Mock.Of<IContentManagerContainer>())
        .AddSingleton(Mock.Of<IGraphicsDeviceContainer>())
        .AddSingleton(Mock.Of<ISpriteBatchContainer>())
        .AddScoped(_ => Mock.Of<IEventQueue>())
        .AddBlueJayLDtk()
        .BuildServiceProvider(new ServiceProviderOptions() { ValidateScopes = true, ValidateOnBuild = true });

      using var first = services.CreateScope();
      using var second = services.CreateScope();
      Assert.NotSame(first.ServiceProvider.GetRequiredService<ILDtkService>(), second.ServiceProvider.GetRequiredService<ILDtkService>());
    }
  }
}
