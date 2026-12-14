using BlueJay.Core;
using Microsoft.Xna.Framework;

namespace BlueJay.LDtk.Data;

/// <summary>
/// A level of a loaded LDtk project
/// </summary>
internal class LDtkLevel : ILDtkLevel
{
  /// <summary>
  /// The layers of this level, top layer first as LDtk saves them
  /// </summary>
  private readonly LDtkLayerInstance[] _layers;

  /// <summary>
  /// The level as read from the file
  /// </summary>
  public Level Instance { get; }

  /// <summary>
  /// The world the level is in
  /// </summary>
  public LDtkWorld World { get; }

  /// <inheritdoc />
  public string Identifier => Instance.Identifier;

  /// <inheritdoc />
  public string Iid => Instance.Iid;

  /// <inheritdoc />
  public Point WorldPosition => new Point((int)Instance.WorldX, (int)Instance.WorldY);

  /// <inheritdoc />
  public Point Size => new Point((int)Instance.PxWid, (int)Instance.PxHei);

  /// <inheritdoc />
  public Color BackgroundColor { get; }

  /// <inheritdoc />
  public IEnumerable<ILDtkLayerInstance> Layers => _layers;

  /// <summary>
  /// The layers of this level, top layer first
  /// </summary>
  internal IReadOnlyList<LDtkLayerInstance> LayerList => _layers;

  /// <summary>
  /// Constructor to wrap a level and its layers
  /// </summary>
  /// <param name="project">The project the level belongs to</param>
  /// <param name="world">The world the level is in</param>
  /// <param name="level">The level as read from the file</param>
  public LDtkLevel(LDtkProject project, LDtkWorld world, Level level)
  {
    Instance = level ?? throw new ArgumentNullException(nameof(level), "Level cannot be null.");
    World = world;

    // __bgColor is already the project's default when the level has none of its own
    BackgroundColor = string.IsNullOrEmpty(level.BgColor) ? Color.Transparent : level.BgColor.FromRGBAHex();

    // Levels saved in their own files have no layers here
    _layers = (level.LayerInstances ?? []).Where(x => x != null).Select(x => new LDtkLayerInstance(project, this, x)).ToArray();
  }

  /// <inheritdoc />
  public ILDtkLayerInstance? GetLayerByIdentifier(string identifier)
    => _layers.FirstOrDefault(x => x.Identifier == identifier);
}
