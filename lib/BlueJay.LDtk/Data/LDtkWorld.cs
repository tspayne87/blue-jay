namespace BlueJay.LDtk.Data;

/// <summary>
/// A world of a loaded LDtk project
/// </summary>
internal class LDtkWorld : ILDtkWorld
{
  /// <summary>
  /// The levels of this world, in the order LDtk saved them
  /// </summary>
  private readonly LDtkLevel[] _levels;

  /// <summary>
  /// The world as read from the file
  /// </summary>
  public World Instance { get; }

  /// <inheritdoc />
  public string Identifier => Instance.Identifier;

  /// <inheritdoc />
  public string Iid => Instance.Iid;

  /// <inheritdoc />
  public IEnumerable<ILDtkLevel> Levels => _levels;

  /// <summary>
  /// The levels of this world
  /// </summary>
  internal IReadOnlyList<LDtkLevel> LevelList => _levels;

  /// <summary>
  /// Constructor to wrap a world and everything in it
  /// </summary>
  /// <param name="project">The project the world belongs to</param>
  /// <param name="world">The world as read from the file</param>
  public LDtkWorld(LDtkProject project, World world)
  {
    Instance = world ?? throw new ArgumentNullException(nameof(world), "World cannot be null.");
    _levels = (world.Levels ?? []).Where(x => x != null).Select(x => new LDtkLevel(project, this, x)).ToArray();
  }

  /// <inheritdoc />
  public ILDtkLevel? GetLevelByIdentifier(string identifier)
    => _levels.FirstOrDefault(x => x.Identifier == identifier);

  /// <inheritdoc />
  public WorldLayout? Layout => Instance.WorldLayout;

  /// <inheritdoc />
  public ILDtkLevel? GetLevelByIid(string iid)
    => _levels.FirstOrDefault(x => x.Iid == iid);
}
