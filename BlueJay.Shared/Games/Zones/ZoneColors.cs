using Microsoft.Xna.Framework;

namespace BlueJay.Shared.Games.Zones
{
  /// <summary>
  /// The colors of the players
  /// </summary>
  public static class ZoneColors
  {
    /// <summary>
    /// The color of a cell without a zone
    /// </summary>
    public static readonly Color Free = new(225, 225, 225);

    /// <summary>
    /// The colors, light enough for black text
    /// </summary>
    private static readonly Color[] _colors =
    {
      Color.CornflowerBlue, Color.Salmon, Color.MediumSeaGreen, Color.Gold, Color.Plum, Color.Turquoise, Color.SandyBrown, Color.DarkGray
    };

    /// <summary>
    /// The color of a seat, or of a free cell
    /// </summary>
    /// <param name="seat">The number of the seat</param>
    public static Color Get(byte seat) => seat == ZoneMatch.Empty ? Free : _colors[seat % _colors.Length];
  }
}
