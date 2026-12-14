using Microsoft.Xna.Framework;
using System;

namespace BlueJay.Shared.Games.LDtk
{
  /// <summary>
  /// Where and how big the sample LDtk map is drawn
  /// </summary>
  internal static class SampleMap
  {
    /// <summary>
    /// The content asset name of the map
    /// </summary>
    public const string AssetName = "SampleMap";

    /// <summary>
    /// How many screen pixels each map pixel takes. The map is 256 pixels across, this fits it under the buttons of the
    /// default 800 by 480 window, and keeps every 16 pixel tile on whole pixels (24)
    /// </summary>
    public const float Scale = 1.5f;

    /// <summary>
    /// Where the top left corner of the map is drawn, below the view's buttons
    /// </summary>
    public static readonly Point Offset = new Point(20, 56);

    /// <summary>
    /// The screen rectangle of something in the map
    /// </summary>
    /// <param name="position">The top left corner in world pixels</param>
    /// <param name="size">The size in map pixels</param>
    /// <returns>Will return where it is drawn on the screen</returns>
    public static Rectangle ToScreen(Point position, Point size)
      => new Rectangle(Offset.X + Scaled(position.X), Offset.Y + Scaled(position.Y), Scaled(size.X), Scaled(size.Y));

    /// <summary>
    /// A length in map pixels as screen pixels
    /// </summary>
    private static int Scaled(int length)
      => (int)MathF.Round(length * Scale);
  }
}
