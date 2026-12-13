using BlueJay.Core.Container;
using Microsoft.Xna.Framework;

namespace BlueJay.Core
{
  /// <summary>
  /// Nine Patch texture is a way to create rectangles from a single 3x3 texture that can draw any type of rectangle with a texture
  /// </summary>
  public class NinePatch
  {
    /// <summary>
    /// The texture that will be used in the nine patch
    /// </summary>
    public ITexture2DContainer Texture { get; private set; }

    /// <summary>
    /// The breaks for the nine patch texture so we can determine where to draw from
    /// </summary>
    public Point Break { get; private set; }

    /// <summary>
    /// The top left render source for the ninepatch
    /// </summary>
    public Rectangle TopLeft => new Rectangle(Point.Zero, Break);

    /// <summary>
    /// The top render source for the ninepatch
    /// </summary>
    public Rectangle Top => new Rectangle(new Point(Break.X, 0), Break);

    /// <summary>
    /// The top right render source for the ninepatch
    /// </summary>
    public Rectangle TopRight => new Rectangle(new Point(Break.X * 2, 0), Break);

    /// <summary>
    /// The middle left render source for the ninepatch
    /// </summary>
    public Rectangle MiddleLeft => new Rectangle(new Point(0, Break.Y), Break);

    /// <summary>
    /// The middle render source for the ninepatch
    /// </summary>
    public Rectangle Middle => new Rectangle(Break, Break);

    /// <summary>
    /// The middle right render source for the ninepatch
    /// </summary>
    public Rectangle MiddleRight => new Rectangle(new Point(Break.X * 2, Break.Y), Break);

    /// <summary>
    /// The bottom left render source for the ninepatch
    /// </summary>
    public Rectangle BottomLeft => new Rectangle(new Point(0, Break.Y * 2), Break);

    /// <summary>
    /// The bottom render source for the ninepatch
    /// </summary>
    public Rectangle Bottom => new Rectangle(new Point(Break.X, Break.Y * 2), Break);

    /// <summary>
    /// The bottom right render source for the ninepatch
    /// </summary>
    public Rectangle BottomRight => new Rectangle(new Point(Break.X * 2, Break.Y * 2), Break);

    /// <summary>
    /// Constructor to build a nine patch texture
    /// </summary>
    /// <param name="texture">The texture we are building from</param>
    public NinePatch(ITexture2DContainer texture)
    {
      if (texture.Width % 3 != 0) throw new ArgumentException("Width value needs to be a multiple of 3", nameof(texture));
      if (texture.Height % 3 != 0) throw new ArgumentException("Height value needs to be a multiple of 3", nameof(texture));
      Texture = texture;
      Break = new Point(Texture.Width / 3, Texture.Height / 3);
    }

    /// <summary>
    /// Works out the nine pieces of a stretched nine patch: the corners keep their size, the edges stretch along their length
    /// and the middle stretches both ways. When the area is smaller than two corners, the corners shrink to fit and show
    /// their outer part. Pieces with no area are left out
    /// </summary>
    /// <param name="width">The width of the area to fill</param>
    /// <param name="height">The height of the area to fill</param>
    /// <param name="position">The top left of the area to fill</param>
    /// <param name="sources">Filled with the source rectangle of each piece, needs room for nine</param>
    /// <param name="destinations">Filled with the destination rectangle of each piece, needs room for nine</param>
    /// <returns>Will return how many pieces were written</returns>
    public int GetStretchedPieces(int width, int height, Point position, Span<Rectangle> sources, Span<Rectangle> destinations)
    {
      if (sources.Length < 9) throw new ArgumentException("Needs room for nine pieces", nameof(sources));
      if (destinations.Length < 9) throw new ArgumentException("Needs room for nine pieces", nameof(destinations));

      Span<int> sourceX = stackalloc int[3];
      Span<int> sourceWidth = stackalloc int[3];
      Span<int> destX = stackalloc int[3];
      Span<int> destWidth = stackalloc int[3];
      Span<int> sourceY = stackalloc int[3];
      Span<int> sourceHeight = stackalloc int[3];
      Span<int> destY = stackalloc int[3];
      Span<int> destHeight = stackalloc int[3];
      Split(Break.X, Math.Max(width, 0), position.X, sourceX, sourceWidth, destX, destWidth);
      Split(Break.Y, Math.Max(height, 0), position.Y, sourceY, sourceHeight, destY, destHeight);

      var count = 0;
      for (var row = 0; row < 3; ++row)
      {
        for (var col = 0; col < 3; ++col)
        {
          if (destWidth[col] <= 0 || destHeight[row] <= 0)
            continue;

          sources[count] = new Rectangle(sourceX[col], sourceY[row], sourceWidth[col], sourceHeight[row]);
          destinations[count] = new Rectangle(destX[col], destY[row], destWidth[col], destHeight[row]);
          count++;
        }
      }
      return count;
    }

    /// <summary>
    /// Splits one axis into its start corner, its stretched middle and its end corner
    /// </summary>
    private static void Split(int size, int length, int start, Span<int> sourceStart, Span<int> sourceLength, Span<int> destStart, Span<int> destLength)
    {
      // Corners keep their size unless two of them do not fit, then each takes half
      var first = Math.Min(size, length / 2);
      var last = Math.Min(size, length - first);
      var middle = length - first - last;

      sourceStart[0] = 0;
      sourceLength[0] = first;
      destStart[0] = start;
      destLength[0] = first;

      sourceStart[1] = size;
      sourceLength[1] = size;
      destStart[1] = start + first;
      destLength[1] = middle;

      // A shrunk end corner shows its outer part, so the outline still closes the shape
      sourceStart[2] = (size * 3) - last;
      sourceLength[2] = last;
      destStart[2] = start + first + middle;
      destLength[2] = last;
    }
  }
}
