using System.Text.Json;
using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using BlueJay.Events.Interfaces;
using BlueJay.LDtk.Data;
using BlueJay.LDtk.Fields;
using BlueJay.Utils;
using Microsoft.Xna.Framework;
using Moq;

namespace BlueJay.LDtk.Test
{
  /// <summary>
  /// The data game code reads besides the tiles: IntGrid values and their names, level fields and neighbours, entity
  /// tags, and the tags and text given to tiles. Also checks that the trimmed model still reads LDtk's files
  /// </summary>
  public class ProjectDataTests
  {
    /// <summary>
    /// A small multi-world project with what the sample map does not have: level fields, neighbours, a GridVania
    /// layout, entity tags, tile tags and text, an external enum and IntGrid groups. Editor data the model skips is
    /// left in, as LDtk saves it
    /// </summary>
    private const string Project = """
      {
        "iid": "p", "jsonVersion": "1.5.3", "externalLevels": false, "worldLayout": null,
        "flags": ["MultiWorlds"], "customCommands": [], "toc": [{ "identifier": "Chest", "instancesData": [] }],
        "defs": {
          "layers": [{
            "__type": "IntGrid", "identifier": "Collisions", "uid": 10, "gridSize": 8, "tilesetDefUid": null,
            "intGridValues": [
              { "value": 1, "identifier": "Wall", "color": "#FF0000", "tile": null, "groupUid": 1 },
              { "value": 2, "identifier": null, "color": "#00FF00", "tile": null, "groupUid": 0 }
            ],
            "intGridValuesGroups": [{ "uid": 1, "identifier": "Solid", "color": null }],
            "autoRuleGroups": [{ "uid": 3, "name": "Rules", "rules": [{ "uid": 4, "pattern": [1, 0, 1] }] }],
            "parallaxFactorX": 0.5, "parallaxFactorY": 0, "parallaxScaling": true
          }],
          "entities": [{ "identifier": "Chest", "uid": 20, "tags": ["Pickup"], "width": 8, "height": 8, "color": "#FFAA00",
            "pivotX": 0, "pivotY": 0, "tileRect": null, "tileRenderMode": "FitInside", "nineSliceBorders": [], "fieldDefs": [{ "uid": 99 }] }],
          "enums": [],
          "externalEnums": [{ "identifier": "Loot", "uid": 30, "values": [{ "id": "Gold", "color": 0, "tileRect": null }], "tags": [],
            "externalRelPath": "Enums/Loot.json", "iconTilesetUid": null }],
          "tilesets": [{ "identifier": "Tiles", "uid": 40, "relPath": "tiles.png", "embedAtlas": null, "pxWid": 36, "pxHei": 18,
            "tileGridSize": 8, "spacing": 2, "padding": 1, "__cWid": 4, "__cHei": 2, "tags": ["Outdoor"], "tagsSourceEnumUid": 30,
            "enumTags": [{ "enumValueId": "Gold", "tileIds": [3, 5] }],
            "customData": [{ "tileId": 5, "data": "{\"damage\":2}" }],
            "cachedPixelData": { "opaqueTiles": "0101", "averageColors": "f00f" }, "savedSelections": [] }],
          "levelFields": [{ "uid": 98 }]
        },
        "levels": [],
        "worlds": [{
          "iid": "w1", "identifier": "Overworld", "worldLayout": "GridVania", "worldGridWidth": 64, "worldGridHeight": 32,
          "levels": [
            {
              "iid": "a", "uid": 0, "identifier": "Start", "worldX": 0, "worldY": 0, "worldDepth": 1, "pxWid": 16, "pxHei": 16,
              "__bgColor": "#112233", "bgRelPath": null, "__bgPos": null,
              "__neighbours": [{ "dir": "e", "levelIid": "b", "levelUid": 1 }],
              "fieldInstances": [
                { "__identifier": "Music", "__type": "String", "__value": "theme", "__tile": null, "defUid": 98, "realEditorValues": [] },
                { "__identifier": "Reward", "__type": "ExternEnum.Loot", "__value": "Gold", "__tile": null, "defUid": 97 }
              ],
              "layerInstances": [{
                "iid": "c", "__identifier": "Collisions", "__type": "IntGrid", "layerDefUid": 10, "levelId": 0,
                "__cWid": 2, "__cHei": 2, "__gridSize": 8, "__opacity": 1, "__pxTotalOffsetX": 0, "__pxTotalOffsetY": 0,
                "__tilesetDefUid": null, "__tilesetRelPath": null, "visible": true, "seed": 123, "optionalRules": [],
                "intGridCsv": [1, 0, 2, 1], "autoLayerTiles": [], "gridTiles": [], "entityInstances": [{
                  "iid": "e", "__identifier": "Chest", "defUid": 20, "__tags": ["Pickup"], "px": [8, 8], "__grid": [1, 1],
                  "__pivot": [0, 0], "__worldX": 8, "__worldY": 8, "width": 8, "height": 8, "__smartColor": "#FFAA00",
                  "__tile": null, "fieldInstances": []
                }]
              }]
            },
            { "iid": "b", "uid": 1, "identifier": "Next", "worldX": 64, "worldY": 0, "pxWid": 16, "pxHei": 16, "__neighbours": [],
              "fieldInstances": [], "layerInstances": [] }
          ]
        }]
      }
      """;

    private static IReadOnlyList<ILDtkWorld> Load(string json)
    {
      var project = JsonSerializer.Deserialize<LDtkObject>(json, Converter.Settings)!;
      var content = new Mock<IContentManagerContainer>();
      content.Setup(x => x.Load<LDtkObject>(It.IsAny<string>())).Returns(project);
      content.Setup(x => x.Load<ITexture2DContainer>(It.IsAny<string>())).Returns(() => new Mock<ITexture2DContainer>().Object);
      return new LDtkService(Mock.Of<IEventQueue>(), content.Object, Mock.Of<IGraphicsDeviceContainer>(), Mock.Of<ISpriteBatchContainer>()).LoadFile("Map");
    }

    private static ILDtkLevel Start() => Load(Project)[0].GetLevelByIdentifier("Start")!;

    [Fact]
    public void TheSampleIntGridKnowsItsValueNames()
    {
      var grid = Load(File.ReadAllText("SampleMap.ldtk"))[0].Levels.Single().GetLayerByIdentifier("DungeonLayer")!.CreateIntGrid();

      Assert.Equal(new[] { "DungeonFloor", "Bridges" }, grid.Definitions.Select(x => x.Identifier));
      Assert.Equal(new Color(0xBE, 0x4A, 0x2F), grid.GetDefinition(2)!.Color);
      Assert.Null(grid.GetDefinition(0));
      Assert.Equal(1, grid[1, 1]);
      Assert.Equal(2, grid[4, 4]);
      Assert.True(grid.Is(4, 4, "Bridges"));
      Assert.Equal(2, grid.ValueAt(new Vector2(4 * 16 + 3, 4 * 16 + 15)));
      Assert.Equal(0, grid[-1, 0]);
      Assert.Equal(0, grid[16, 0]);
    }

    [Fact]
    public void IntGridValuesHaveTheirGroup()
    {
      var grid = Start().GetLayerByIdentifier("Collisions")!.CreateIntGrid();

      Assert.Equal(new LDtkIntGridValue(1, "Wall", new Color(255, 0, 0), "Solid"), grid.GetDefinition(1));
      Assert.Null(grid.GetDefinition(2)!.Group);
      Assert.True(grid.Is(0, 0, "Wall"));
      Assert.True(grid.Is(1, 1, "Wall"));
      Assert.False(grid.Is(1, 0, "Wall"));
    }

    [Fact]
    public void ALevelHasItsFieldsAndNeighbours()
    {
      var level = Start();

      Assert.Equal("theme", Assert.IsType<StringField>(level.GetField("Music")).Value);
      Assert.Equal("Gold", Assert.IsType<EnumField>(level.GetField("Reward")).Enum);
      Assert.Null(level.GetField("Missing"));
      Assert.Equal(1, level.Depth);
      Assert.Equal(new[] { new LDtkNeighbour("e", "b") }, level.Neighbours);
      Assert.Equal("Next", level.World.GetLevelByIid(level.Neighbours[0].LevelIid)!.Identifier);
    }

    [Fact]
    public void AWorldHasItsLayout()
    {
      Assert.Equal(WorldLayout.GridVania, Load(Project)[0].Layout);
      Assert.Equal(WorldLayout.Free, Load(File.ReadAllText("SampleMap.ldtk"))[0].Layout);
    }

    [Fact]
    public void AnEntityHasItsTagsCellColorAndLayer()
    {
      var layer = Start().GetLayerByIdentifier("Collisions")!;
      var chest = layer.Entities.Single();

      Assert.Equal(new[] { "Pickup" }, chest.Tags);
      Assert.True(chest.HasTag("Pickup"));
      Assert.False(chest.HasTag("Enemy"));
      Assert.Equal(new Point(1, 1), chest.GridPosition);
      Assert.Equal(new Color(0xFF, 0xAA, 0x00), chest.Color);
      Assert.Same(layer, chest.Layer);
    }

    [Fact]
    public void TheSampleEntitiesHaveTheirCellAndColor()
    {
      var entity = Load(File.ReadAllText("SampleMap.ldtk"))[0].Levels.Single().GetLayerByIdentifier("Entities")!.Entities
        .Single(x => x.Iid == "c5b9b4a0-3740-11f0-ad6d-85200cad2dc7");

      Assert.Equal(new Point(2, 6), entity.GridPosition);
      Assert.Equal(new Color(0x11, 0x67, 0xCD), entity.Color);
      Assert.Empty(entity.Tags);
      Assert.IsType<IntegerField>(entity.GetField("Integer"));
    }

    [Fact]
    public void TilesHaveTheirTagsAndText()
    {
      var root = JsonSerializer.Deserialize<LDtkObject>(Project, Converter.Settings)!;
      var project = new LDtkProject(root, "Map", Mock.Of<IContentManagerContainer>(), Mock.Of<IGraphicsDeviceContainer>(), Mock.Of<ISpriteBatchContainer>());
      var tileset = project.FindTileset(40)!;

      Assert.Equal("Tiles", tileset.Identifier);
      Assert.Equal(new[] { "Outdoor" }, tileset.Tags);
      Assert.Equal(new Point(4, 2), tileset.Cells);
      Assert.True(tileset.HasEnumTag(5, "Gold"));
      Assert.Equal(new[] { "Gold" }, tileset.GetEnumTags(3));
      Assert.Empty(tileset.GetEnumTags(4));
      Assert.Equal("{\"damage\":2}", tileset.GetCustomData(5));
      Assert.Null(tileset.GetCustomData(3));

      // Tile 5 is the second column of the second row: padding 1, then 8 pixel tiles 2 apart
      Assert.Equal(new Rectangle(11, 11, 8, 8), tileset.GetSourceRectangle(5));
      Assert.Null(project.FindTileset(41));
    }

    [Fact]
    public void ATileLayerHasItsTileset()
    {
      var level = Load(File.ReadAllText("SampleMap.ldtk"))[0].Levels.Single();

      Assert.Equal("Dungeon", level.GetLayerByIdentifier("DungeonPainter")!.Tileset!.Identifier);
      Assert.Null(level.GetLayerByIdentifier("Entities")!.Tileset);
    }

    [Fact]
    public void EditorDataIsSkipped()
    {
      // The project above holds auto-layer rules, field definitions, a table of contents and cached pixel data; none of it
      // is in the model, and reading still works
      var root = JsonSerializer.Deserialize<LDtkObject>(Project, Converter.Settings)!;

      Assert.Equal("1.5.3", root.JsonVersion);
      Assert.Equal(TileRenderMode.FitInside, root.Defs.Entities[0].TileRenderMode);
      Assert.Equal("Enums/Loot.json", root.Defs.ExternalEnums[0].ExternalRelPath);
      Assert.Equal(0.5, root.Defs.Layers[0].ParallaxFactorX);
      Assert.Null(typeof(LayerDefinition).GetProperty("AutoRuleGroups"));
      Assert.Null(typeof(LDtkObject).GetProperty("Toc"));
      Assert.Null(typeof(TilesetDefinition).GetProperty("CachedPixelData"));
    }
  }
}
