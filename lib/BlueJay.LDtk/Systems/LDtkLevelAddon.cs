using BlueJay.Component.System.Interfaces;
using BlueJay.LDtk.Data;

namespace BlueJay.LDtk.Systems;

/// <summary>
/// Draws the background color of an LDtk level with <see cref="LDtkRenderingSystem"/>, under every tile layer. The
/// entity's <c>PositionAddon</c> is where the world's origin is drawn; the level is placed from there by its world
/// position
/// </summary>
public struct LDtkLevelAddon : IAddon
{
  /// <summary>
  /// The level whose background is drawn
  /// </summary>
  public ILDtkLevel Level { get; set; }

  /// <summary>
  /// How many drawn pixels each map pixel takes
  /// </summary>
  public float Scale { get; set; }

  /// <summary>
  /// Constructor to build out the addon
  /// </summary>
  /// <param name="level">The level whose background is drawn</param>
  /// <param name="scale">How many drawn pixels each map pixel takes</param>
  public LDtkLevelAddon(ILDtkLevel level, float scale = 1f)
  {
    Level = level;
    Scale = scale;
  }
}
