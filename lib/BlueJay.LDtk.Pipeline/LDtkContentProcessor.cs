using System.ComponentModel;
using System.Text.Json;
using Microsoft.Xna.Framework.Content.Pipeline;
using Microsoft.Xna.Framework.Content.Pipeline.Graphics;
using Microsoft.Xna.Framework.Content.Pipeline.Processors;

namespace BlueJay.LDtk.Pipeline;

/// <summary>
/// Turns the project JSON into <see cref="LDtkData"/>, and builds the tilesets the project uses so they do not have to be
/// added to the content project by hand
/// </summary>
[ContentProcessor(DisplayName = "LDtk Processor - BlueJay")]
public class LDtkContentProcessor : ContentProcessor<string, LDtkData>
{
  /// <summary>
  /// Whether to build each tileset image the project points to, with the default texture settings (magenta color key, premultiplied alpha). Turn it off
  /// to build them yourself, such as with other texture settings
  /// </summary>
  [DefaultValue(true)]
  [DisplayName("Build Tilesets")]
  public bool BuildTilesets { get; set; } = true;

  /// <inheritdoc />
  public override LDtkData Process(string input, ContentProcessorContext context)
  {
    if (BuildTilesets)
    {
      foreach (var path in TilesetPaths(input))
        BuildTileset(path, context);
    }
    return new LDtkData(input);
  }

  /// <summary>
  /// Finds the image paths of the project's tilesets, as LDtk saved them: relative to the project file. Embedded atlases
  /// have no path and are skipped
  /// </summary>
  /// <param name="json">The project JSON</param>
  /// <returns>Will return each path once</returns>
  public static IReadOnlyList<string> TilesetPaths(string json)
  {
    var paths = new List<string>();
    using var doc = JsonDocument.Parse(json);
    if (!doc.RootElement.TryGetProperty("defs", out var defs) || !defs.TryGetProperty("tilesets", out var tilesets) || tilesets.ValueKind != JsonValueKind.Array)
      return paths;

    foreach (var tileset in tilesets.EnumerateArray())
    {
      if (tileset.TryGetProperty("relPath", out var relPath) && relPath.ValueKind == JsonValueKind.String)
      {
        var path = relPath.GetString();
        if (!string.IsNullOrEmpty(path) && !paths.Contains(path, StringComparer.OrdinalIgnoreCase))
          paths.Add(path);
      }
    }
    return paths;
  }

  /// <summary>
  /// Works out the asset name a tileset is built under, matching the name BlueJay.LDtk loads it by: the image's path
  /// relative to the content output folder, without its extension
  /// </summary>
  /// <param name="outputDirectory">The content output folder</param>
  /// <param name="projectOutputFile">Where the project's own <c>.xnb</c> is written</param>
  /// <param name="relativePath">The tileset path as LDtk saved it</param>
  /// <returns>Will return the asset name, or null when the image is outside the content folder</returns>
  public static string? TilesetAssetName(string outputDirectory, string projectOutputFile, string relativePath)
  {
    var folder = Path.GetDirectoryName(Path.GetFullPath(projectOutputFile)) ?? string.Empty;
    var target = Path.GetFullPath(Path.Combine(folder, Path.ChangeExtension(relativePath, null)));
    var name = Path.GetRelativePath(Path.GetFullPath(outputDirectory), target).Replace('\\', '/');
    return name == ".." || name.StartsWith("../") || Path.IsPathRooted(name) ? null : name;
  }

  private static void BuildTileset(string relativePath, ContentProcessorContext context)
  {
    var projectFolder = Path.GetDirectoryName(context.SourceIdentity.SourceFilename) ?? string.Empty;
    var source = Path.GetFullPath(Path.Combine(projectFolder, relativePath));
    if (!File.Exists(source))
    {
      context.Logger.Log(LogLevel.Warning, $"Skipped the LDtk tileset {relativePath}: the file {source} does not exist.");
      return;
    }

    var assetName = TilesetAssetName(context.OutputDirectory, context.OutputFilename, relativePath);
    if (assetName == null)
    {
      context.Logger.Log(LogLevel.Warning, $"Skipped the LDtk tileset {relativePath}: it is outside the content folder, so it would not load under the name BlueJay.LDtk looks for.");
      return;
    }

    context.Logger.Log(LogLevel.Info, $"Building the LDtk tileset {relativePath} as {assetName}");
    context.BuildAsset<TextureContent, TextureContent>(new ExternalReference<TextureContent>(source), new TextureImporter(), new TextureProcessor(), assetName);
  }
}
