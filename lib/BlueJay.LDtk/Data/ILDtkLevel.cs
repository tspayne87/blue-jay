namespace BlueJay.LDtk.Data;

/// <summary>
/// A level of an LDtk project
/// </summary>
public interface ILDtkLevel
{
  /// <summary>
  /// The identifier of the level
  /// </summary>
  string Identifier { get; }

  /// <summary>
  /// The unique instance id of the level
  /// </summary>
  string Iid { get; }

  /// <summary>
  /// The layers of the level, top layer first as LDtk saves them
  /// </summary>
  IEnumerable<ILDtkLayerInstance> Layers { get; }

  /// <summary>
  /// Finds a layer by its identifier
  /// </summary>
  /// <param name="identifier">The identifier of the layer</param>
  /// <returns>Will return the layer, or null when there is none</returns>
  ILDtkLayerInstance? GetLayerByIdentifier(string identifier);
}
