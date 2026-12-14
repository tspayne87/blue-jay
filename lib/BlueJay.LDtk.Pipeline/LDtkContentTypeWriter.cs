using Microsoft.Xna.Framework.Content.Pipeline;
using Microsoft.Xna.Framework.Content.Pipeline.Serialization.Compiler;

namespace BlueJay.LDtk.Pipeline;

/// <summary>
/// Writes the project JSON into the <c>.xnb</c>, read back by <c>BlueJay.LDtk.LDtkContentTypeReader</c>
/// </summary>
[ContentTypeWriter]
public class LDtkContentTypeWriter : ContentTypeWriter<LDtkData>
{
  /// <inheritdoc />
  public override string GetRuntimeReader(TargetPlatform targetPlatform)
    => "BlueJay.LDtk.LDtkContentTypeReader, BlueJay.LDtk";

  /// <inheritdoc />
  protected override void Write(ContentWriter output, LDtkData value)
    => output.Write(value.Json);
}
