using BlueJay.LDtk.Pipeline;
using Microsoft.Xna.Framework.Content.Pipeline;
using Moq;

namespace BlueJay.LDtk.Test
{
  /// <summary>
  /// The content pipeline: checking the project file, and finding and naming the tilesets it builds
  /// </summary>
  public class PipelineTests
  {
    [Fact]
    public void ImporterReturnsTheProjectJson()
    {
      var json = new LDtkContentImporter().Import("SampleMap.ldtk", ImporterContext());

      Assert.Equal(File.ReadAllText("SampleMap.ldtk"), json);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"defs\": ")]
    public void ImporterRejectsAFileThatIsNotJson(string text)
    {
      var path = Path.Combine(AppContext.BaseDirectory, $"not-json-{Guid.NewGuid():N}.ldtk");
      File.WriteAllText(path, text);
      try
      {
        Assert.Throws<InvalidContentException>(() => new LDtkContentImporter().Import(path, ImporterContext()));
      }
      finally
      {
        File.Delete(path);
      }
    }

    [Fact]
    public void FindsTheSampleMapTileset()
    {
      Assert.Equal(new[] { "dungeon_tiles.png" }, LDtkContentProcessor.TilesetPaths(File.ReadAllText("SampleMap.ldtk")));
    }

    [Fact]
    public void SkipsEmbeddedAtlasesAndRepeats()
    {
      var json = "{ \"defs\": { \"tilesets\": [ { \"relPath\": \"tiles/a.png\" }, { \"relPath\": null, \"embedAtlas\": \"LdtkIcons\" }, { \"relPath\": \"tiles/A.png\" }, { \"relPath\": \"b.png\" } ] } }";

      Assert.Equal(new[] { "tiles/a.png", "b.png" }, LDtkContentProcessor.TilesetPaths(json));
    }

    [Fact]
    public void FindsNothingWithoutDefinitions()
    {
      Assert.Empty(LDtkContentProcessor.TilesetPaths("{}"));
    }

    [Theory]
    [InlineData("Maps/World.xnb", "tiles.png", "Maps/tiles")]
    [InlineData("Maps/World.xnb", "../Art/tiles.png", "Art/tiles")]
    [InlineData("World.xnb", "./Art/./tiles.png", "Art/tiles")]
    [InlineData("World.xnb", "Art\\tiles.png", "Art/tiles")]
    public void NamesTilesetsTheWayTheRuntimeLoadsThem(string projectOutput, string relativePath, string expected)
    {
      var output = Path.Combine(AppContext.BaseDirectory, "content");

      Assert.Equal(expected, LDtkContentProcessor.TilesetAssetName(output, Path.Combine(output, projectOutput), relativePath));
    }

    [Fact]
    public void LeavesOutTilesetsOutsideTheContentFolder()
    {
      var output = Path.Combine(AppContext.BaseDirectory, "content");

      Assert.Null(LDtkContentProcessor.TilesetAssetName(output, Path.Combine(output, "World.xnb"), "../tiles.png"));
    }

    [Fact]
    public void ProcessorKeepsTheJson()
    {
      var context = new Mock<ContentProcessorContext>();
      var processor = new LDtkContentProcessor() { BuildTilesets = false };

      Assert.Equal("{}", processor.Process("{}", context.Object).Json);
    }

    private static ContentImporterContext ImporterContext()
    {
      var context = new Mock<ContentImporterContext>();
      context.SetupGet(x => x.Logger).Returns(new Mock<ContentBuildLogger>().Object);
      return context.Object;
    }
  }
}
