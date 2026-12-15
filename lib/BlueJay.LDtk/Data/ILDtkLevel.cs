using Microsoft.Xna.Framework;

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
  /// Where the level is in its world, in pixels. Layers and entities are placed relative to it
  /// </summary>
  Point WorldPosition { get; }

  /// <summary>
  /// The width and height of the level, in pixels
  /// </summary>
  Point Size { get; }

  /// <summary>
  /// The background color of the level, the project's default when the level does not set its own. Transparent when
  /// there is none
  /// </summary>
  Color BackgroundColor { get; }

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

  /// <summary>
  /// The world the level is in
  /// </summary>
  ILDtkWorld World { get; }

  /// <summary>
  /// The depth of the level, for levels stacked on top of each other in the world
  /// </summary>
  int Depth { get; }

  /// <summary>
  /// The levels next to this one
  /// </summary>
  IReadOnlyList<LDtkNeighbour> Neighbours { get; }

  /// <summary>
  /// The level's own fields, read the first time they are asked for
  /// </summary>
  IReadOnlyList<Fields.Field> Fields { get; }

  /// <summary>
  /// Finds one of the level's fields by name
  /// </summary>
  /// <param name="identifier">The name of the field</param>
  /// <returns>Will return the field, or null when the level has none with that name</returns>
  Fields.Field? GetField(string identifier);
}
