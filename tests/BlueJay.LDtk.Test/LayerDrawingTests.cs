using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using BlueJay.LDtk.Data;
using BlueJay.LDtk.Systems;
using BlueJay.Moq;
using BlueJay.Utils;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Moq;

namespace BlueJay.LDtk.Test
{
  /// <summary>
  /// Tests that LDtk tile layers are drawn where and how LDtk shows them: placed by their level and offset, with each
  /// tile's own transparency, and not at all when hidden
  /// </summary>
  public class LayerDrawingTests
  {
    /// <summary>
    /// A tile layer in a level at (100, 50) in its world, moved (8, 4) by its offset, holding one flipped half see
    /// through tile at (16, 0)
    /// </summary>
    private static LDtkLayerInstance TileLayer(bool visible = true, double opacity = 0.5)
    {
      var root = new LDtkObject() { Iid = "root", Levels = [], Defs = new Definitions() { Enums = [], Tilesets = [] } };
      var project = new LDtkProject(root, "Map", Mock.Of<IContentManagerContainer>(), Mock.Of<IGraphicsDeviceContainer>(), Mock.Of<ISpriteBatchContainer>());
      var world = new LDtkWorld(project, new World() { Iid = "w", Levels = [] });
      var level = new LDtkLevel(project, world, new Level() { Iid = "l", WorldX = 100, WorldY = 50, PxWid = 64, PxHei = 32, LayerInstances = [] });
      return new LDtkLayerInstance(project, level, new LayerInstance()
      {
        Iid = "t",
        Type = "Tiles",
        GridSize = 16,
        CWid = 4,
        CHei = 2,
        Opacity = opacity,
        Visible = visible,
        PxTotalOffsetX = 8,
        PxTotalOffsetY = 4,
        EntityInstances = [],
        AutoLayerTiles = [],
        GridTiles = [new TileInstance() { Px = [16, 0], Src = [32, 48], A = 0.5, F = 1 }],
      });
    }

    [Fact]
    public void ALayerKnowsWhereItIsAndIfItIsShown()
    {
      var layer = TileLayer(visible: false);

      Assert.False(layer.Visible);
      Assert.Equal(new Point(8, 4), layer.Offset);
      Assert.Equal(16, layer.GridSize);
      Assert.Equal(new Point(64, 32), layer.Size);
      Assert.Equal(new Point(100, 50), layer.Level.WorldPosition);
      Assert.Equal(new Point(64, 32), layer.Level.Size);
    }

    [Fact]
    public void TilesAreDrawnWithTheirOwnTransparencyAndScaled()
    {
      var batch = new Mock<ISpriteBatchContainer>();
      var tileset = Mock.Of<ITexture2DContainer>();

      TileLayer().DrawTiles(batch.Object, tileset, new Vector2(10, 20), 2f);

      // Layer opacity 0.5 times tile alpha 0.5, and the tile's (16, 0) doubled
      batch.Verify(x => x.Draw(tileset, new Vector2(42, 20), new Rectangle(32, 48, 16, 16), Color.White * 0.25f, 0f, Vector2.Zero, 2f, SpriteEffects.FlipHorizontally, 0f), Times.Once);
    }

    [Fact]
    public void TheSystemPlacesALayerByItsLevelAndOffset()
    {
      using var game = new MockComponentSystemGame();
      game.Provider.AddSystem<LDtkRenderingSystem>();
      var tileset = Mock.Of<ITexture2DContainer>();
      var entities = game.Provider.GetRequiredService<IEntityCollection>();
      var entity = entities.Add(entities.Create(), "map");
      entity.Add(new PositionAddon(new Vector2(-200, -60)));
      entity.Add(new LDtkTileLayerAddon(TileLayer(), tileset, 2f));

      game.NextTick();

      // Origin (-200, -60) + (level (100, 50) + offset (8, 4) + tile (16, 0)) * 2, inside the mock's 100 x 100 screen
      game.SpriteBatch.Verify(x => x.Draw(tileset, new Vector2(48, 48), It.IsAny<Rectangle?>(), It.IsAny<Color>(), 0f, Vector2.Zero, 2f, It.IsAny<SpriteEffects>(), 0f), Times.Once);
    }

    [Fact]
    public void TheSystemSkipsLayersHiddenInLDtk()
    {
      using var game = new MockComponentSystemGame();
      game.Provider.AddSystem<LDtkRenderingSystem>();
      var tileset = Mock.Of<ITexture2DContainer>();
      var entities = game.Provider.GetRequiredService<IEntityCollection>();
      var entity = entities.Add(entities.Create(), "map");
      entity.Add(new PositionAddon(Vector2.Zero));
      entity.Add(new LDtkTileLayerAddon(TileLayer(visible: false), tileset));

      game.NextTick();

      game.SpriteBatch.Verify(x => x.Draw(tileset, It.IsAny<Vector2>(), It.IsAny<Rectangle?>(), It.IsAny<Color>(), It.IsAny<float>(), It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<SpriteEffects>(), It.IsAny<float>()), Times.Never);
    }

    [Fact]
    public void TheSystemDrawsLevelBackgroundsWhereTheLevelIs()
    {
      using var game = new MockComponentSystemGame();
      game.Provider.AddSystem<LDtkRenderingSystem>();
      var root = new LDtkObject() { Iid = "root", Levels = [], Defs = new Definitions() { Enums = [], Tilesets = [] } };
      var project = new LDtkProject(root, "Map", Mock.Of<IContentManagerContainer>(), Mock.Of<IGraphicsDeviceContainer>(), Mock.Of<ISpriteBatchContainer>());
      var world = new LDtkWorld(project, new World() { Iid = "w", Levels = [] });
      var colored = new LDtkLevel(project, world, new Level() { Iid = "a", WorldX = 100, WorldY = 50, PxWid = 64, PxHei = 32, BgColor = "#102030", LayerInstances = [] });
      var bare = new LDtkLevel(project, world, new Level() { Iid = "b", PxWid = 64, PxHei = 32, LayerInstances = [] });

      var entities = game.Provider.GetRequiredService<IEntityCollection>();
      foreach (var level in new[] { colored, bare })
      {
        var entity = entities.Add(entities.Create(), "levels");
        entity.Add(new PositionAddon(new Vector2(5, 6)));
        entity.Add(new LDtkLevelAddon(level, 2f));
      }

      game.NextTick();

      // Origin (5, 6) + level (100, 50) * 2, size (64, 32) * 2; the level without a color draws nothing
      game.SpriteBatch.Verify(x => x.DrawRectangle(128, 64, new Vector2(205, 106), new Color(0x10, 0x20, 0x30)), Times.Once);
      game.SpriteBatch.Verify(x => x.DrawRectangle(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<Vector2>(), It.IsAny<Color>()), Times.Once);
    }

    [Fact]
    public void TheSampleMapLayersAreShownAtTheOrigin()
    {
      var project = System.Text.Json.JsonSerializer.Deserialize<LDtkObject>(File.ReadAllText("SampleMap.ldtk"), Converter.Settings)!;
      var level = new LDtkProject(project, "SampleMap", Mock.Of<IContentManagerContainer>(), Mock.Of<IGraphicsDeviceContainer>(), Mock.Of<ISpriteBatchContainer>()).Worlds[0].LevelList[0];

      Assert.Equal(new Point(256, 256), level.Size);
      Assert.All(level.LayerList, x => Assert.True(x.Visible));
      Assert.All(level.LayerList, x => Assert.Equal(Point.Zero, x.Offset));
    }
  }
}
