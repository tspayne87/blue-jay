using System.Text.Json;
using Microsoft.Xna.Framework.Content.Pipeline;

namespace BlueJay.LDtk.Pipeline;

/// <summary>
/// Reads an <c>.ldtk</c> project file and checks that it is JSON
/// </summary>
[ContentImporter(new[] { ".ldtk" }, DisplayName = "LDtk Importer - BlueJay", DefaultProcessor = nameof(LDtkContentProcessor))]
public class LDtkContentImporter : ContentImporter<string>
{
  /// <inheritdoc />
  public override string Import(string filename, ContentImporterContext context)
  {
    context.Logger.Log(LogLevel.Info, $"Importing LDtk project {filename}");

    var json = File.ReadAllText(filename);
    if (string.IsNullOrWhiteSpace(json))
      throw new InvalidContentException("The LDtk project is empty.", new ContentIdentity(filename));

    try
    {
      using var _ = JsonDocument.Parse(json);
    }
    catch (JsonException ex)
    {
      throw new InvalidContentException($"The LDtk project is not valid JSON: {ex.Message}", new ContentIdentity(filename), ex);
    }
    return json;
  }
}
