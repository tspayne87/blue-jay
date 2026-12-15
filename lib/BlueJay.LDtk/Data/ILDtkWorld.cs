namespace BlueJay.LDtk.Data;

/// <summary>
/// A world of an LDtk project. A project that does not use multiple worlds has one world holding all of its levels
/// </summary>
public interface ILDtkWorld
{
  /// <summary>
  /// The identifier of the world, <c>World</c> for a project that does not use multiple worlds
  /// </summary>
  string Identifier { get; }

  /// <summary>
  /// The unique instance id of the world
  /// </summary>
  string Iid { get; }

  /// <summary>
  /// The levels of the world
  /// </summary>
  IEnumerable<ILDtkLevel> Levels { get; }

  /// <summary>
  /// Finds a level by its identifier
  /// </summary>
  /// <param name="identifier">The identifier of the level</param>
  /// <returns>Will return the level, or null when there is none</returns>
  ILDtkLevel? GetLevelByIdentifier(string identifier);

  /// <summary>
  /// How the levels are laid out; null when the file does not say
  /// </summary>
  WorldLayout? Layout { get; }

  /// <summary>
  /// Finds a level by its unique id, such as a <see cref="LDtkNeighbour.LevelIid"/>
  /// </summary>
  /// <param name="iid">The level's unique id</param>
  /// <returns>Will return the level, or null when the world has none with that id</returns>
  ILDtkLevel? GetLevelByIid(string iid);
}
