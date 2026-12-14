using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using BlueJay.Core.Interfaces;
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
  /// Tests that layer tiles are kept as small structs sorted by grid cell, and that only the tiles in view are drawn
  /// </summary>
  public class LayerCullingTests
  {
    /// <summary>
    /// A tile layer of 16 pixel cells, holding the given tiles
    /// </summary>
    private static LDtkLayerInstance Layer(int columns, int rows, params TileInstance[] tiles)
    {
      var root = new LDtkObject() { Iid = "root", Levels = [], Defs = new Definitions() { Enums = [], Tilesets = [] } };
      var project = new LDtkProject(root, "Map", Mock.Of<IContentManagerContainer>(), Mock.Of<IGraphicsDeviceContainer>(), Mock.Of<ISpriteBatchContainer>());
      var world = new LDtkWorld(project, new World() { Iid = "w", Levels = [] });
      var level = new LDtkLevel(project, world, new Level() { Iid = "l", PxWid = columns * 16, PxHei = rows * 16, LayerInstances = [] });
      return new LDtkLayerInstance(project, level, new LayerInstance()
      {
        Iid = "t",
        Type = "AutoLayer",
        GridSize = 16,
        CWid = columns,
        CHei = rows,
        Opacity = 1,
        Visible = true,
        EntityInstances = [],
        AutoLayerTiles = tiles,
      });
    }

    private static TileInstance Tile(int x, int y, int id = 0) => new TileInstance() { Px = [x, y], Src = [id * 16, 0], T = id, A = 1, D = [id] };

    /// <summary>
    /// A full grid, one tile in each cell
    /// </summary>
    private static LDtkLayerInstance Grid(int columns, int rows)
      => Layer(columns, rows, Enumerable.Range(0, columns * rows).Select(i => Tile(i % columns * 16, i / columns * 16)).ToArray());

    private static List<Vector2> Drawn(Action<ISpriteBatchContainer> draw)
    {
      var drawn = new List<Vector2>();
      var batch = new Mock<ISpriteBatchContainer>();
      batch.Setup(x => x.Draw(It.IsAny<ITexture2DContainer>(), It.IsAny<Vector2>(), It.IsAny<Rectangle?>(), It.IsAny<Color>(), It.IsAny<float>(), It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<SpriteEffects>(), It.IsAny<float>()))
        .Callback((ITexture2DContainer _, Vector2 at, Rectangle? _, Color _, float _, Vector2 _, float _, SpriteEffects _, float _) => drawn.Add(at));
      draw(batch.Object);
      return drawn;
    }

    [Fact]
    public void TilesAreSortedByRowThenColumnKeepingTheOrderInACell()
    {
      var layer = Layer(4, 4, Tile(32, 16, 1), Tile(0, 16, 2), Tile(16, 0, 3), Tile(0, 16, 4));

      // Row 0 first, then row 1 by column; the two tiles in cell (0, 1) keep their order
      Assert.Equal(new[] { 3, 2, 4, 1 }, layer.Tiles.Select(x => x.TileId));
      Assert.Equal(new Point(16, 0), layer.Tiles[0].Position);
      Assert.Equal(new Point(48, 0), layer.Tiles[0].Source);
    }

    [Fact]
    public void TheFileTilesAreLetGoAfterReading()
    {
      var layer = Layer(2, 2, Tile(0, 0));

      Assert.Single(layer.Tiles);
      Assert.Empty(layer.Instance.AutoLayerTiles);
      Assert.Empty(layer.Instance.GridTiles);
    }

    [Fact]
    public void TileFlagsBecomeTheFlip()
    {
      var tile = Tile(0, 0);
      tile.F = 3;
      tile.A = 0.25;

      var read = Layer(1, 1, tile).Tiles[0];

      Assert.Equal(SpriteEffects.FlipHorizontally | SpriteEffects.FlipVertically, read.Flip);
      Assert.Equal(0.25f, read.Alpha);
    }

    [Fact]
    public void OnlyTilesTouchingTheViewAreDrawn()
    {
      var layer = Grid(10, 10);

      // Cells 2 to 4 across and 3 to 5 down; the edges are exclusive
      var drawn = Drawn(batch => layer.DrawTiles(batch, null!, Vector2.Zero, 1f, new Rectangle(32, 48, 48, 48)));

      Assert.Equal(9, drawn.Count);
      Assert.All(drawn, x => Assert.InRange(x.X, 32, 64));
      Assert.All(drawn, x => Assert.InRange(x.Y, 48, 80));
    }

    [Fact]
    public void TheViewIsInTheSameSpaceAsThePosition()
    {
      var layer = Grid(10, 10);

      // Drawn at (100, 100) twice as big: the view (100, 100) to (164, 132) is cells 0 to 1 across and row 0
      var drawn = Drawn(batch => layer.DrawTiles(batch, null!, new Vector2(100, 100), 2f, new Rectangle(100, 100, 64, 32)));

      Assert.Equal(new[] { new Vector2(100, 100), new Vector2(132, 100) }, drawn);
    }

    [Fact]
    public void APartlySeenTileIsDrawn()
    {
      var layer = Grid(10, 10);

      var drawn = Drawn(batch => layer.DrawTiles(batch, null!, Vector2.Zero, 1f, new Rectangle(31, 31, 2, 2)));

      Assert.Equal(new[] { new Vector2(16, 16), new Vector2(32, 16), new Vector2(16, 32), new Vector2(32, 32) }, drawn);
    }

    [Fact]
    public void TilesOutsideTheGridAreStillFound()
    {
      var layer = Layer(4, 4, Tile(-16, -16, 1), Tile(80, 80, 2), Tile(16, 16, 3));

      Assert.Equal(new[] { new Vector2(-16, -16) }, Drawn(batch => layer.DrawTiles(batch, null!, Vector2.Zero, 1f, new Rectangle(-20, -20, 8, 8))));
      Assert.Equal(new[] { new Vector2(80, 80) }, Drawn(batch => layer.DrawTiles(batch, null!, Vector2.Zero, 1f, new Rectangle(90, 90, 8, 8))));
    }

    [Fact]
    public void NothingIsDrawnForAViewAwayFromTheLayer()
    {
      var layer = Grid(10, 10);

      Assert.Empty(Drawn(batch => layer.DrawTiles(batch, null!, Vector2.Zero, 1f, new Rectangle(500, 0, 100, 100))));
      Assert.Equal(100, Drawn(batch => layer.DrawTiles(batch, null!, Vector2.Zero, 1f)).Count);
    }

    [Fact]
    public void TheSystemDrawsOnlyWhatIsOnTheScreen()
    {
      using var game = new MockComponentSystemGame();
      game.Provider.AddSystem<LDtkRenderingSystem>();
      var entities = game.Provider.GetRequiredService<IEntityCollection>();
      var entity = entities.Add(entities.Create(), "map");
      entity.Add(new PositionAddon(Vector2.Zero));
      entity.Add(new LDtkTileLayerAddon(Grid(20, 20), Mock.Of<ITexture2DContainer>()));

      game.NextTick();

      // The mock screen is 100 x 100: columns and rows 0 to 6
      game.SpriteBatch.Verify(x => x.Draw(It.IsAny<ITexture2DContainer>(), It.IsAny<Vector2>(), It.IsAny<Rectangle?>(), It.IsAny<Color>(), It.IsAny<float>(), It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<SpriteEffects>(), It.IsAny<float>()), Times.Exactly(49));
    }

    [Fact]
    public void TheSystemFollowsTheCamera()
    {
      // The camera has moved to (500, 300); the mock screen is 100 x 100
      var camera = new Mock<ICamera>();
      camera.Setup(x => x.GetTransformMatrix).Returns(Matrix.CreateTranslation(-500, -300, 0));
      using var game = new MockComponentSystemGame(services => services.AddSingleton(camera.Object));
      game.Provider.AddSystem<LDtkRenderingSystem>();
      var entities = game.Provider.GetRequiredService<IEntityCollection>();
      var entity = entities.Add(entities.Create(), "map");
      entity.Add(new PositionAddon(Vector2.Zero));
      entity.Add(new LDtkTileLayerAddon(Grid(64, 64), Mock.Of<ITexture2DContainer>()));

      var drawn = new List<Vector2>();
      game.SpriteBatch.Setup(x => x.Draw(It.IsAny<ITexture2DContainer>(), It.IsAny<Vector2>(), It.IsAny<Rectangle?>(), It.IsAny<Color>(), It.IsAny<float>(), It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<SpriteEffects>(), It.IsAny<float>()))
        .Callback((ITexture2DContainer _, Vector2 at, Rectangle? _, Color _, float _, Vector2 _, float _, SpriteEffects _, float _) => drawn.Add(at));

      game.NextTick();

      // Columns 31 to 37 and rows 18 to 24
      Assert.Equal(49, drawn.Count);
      Assert.Contains(new Vector2(496, 288), drawn);
      Assert.Contains(new Vector2(592, 384), drawn);
      Assert.DoesNotContain(new Vector2(480, 288), drawn);
    }
  }
}
