using Microsoft.Xna.Framework;

namespace BlueJay.LDtk.Data;

/// <summary>
/// The values of an IntGrid layer, such as which cells are walls or water, with the names LDtk gives them
/// </summary>
public sealed class IntGrid
{
  private readonly Dictionary<int, LDtkIntGridValue> _definitions;

  /// <summary>
  /// The values, row by row; 0 is an empty cell
  /// </summary>
  public int[] Grid { get; }

  /// <summary>
  /// The number of cells across
  /// </summary>
  public int Width { get; }

  /// <summary>
  /// The number of cells down
  /// </summary>
  public int Height { get; }

  /// <summary>
  /// The size of a cell, in pixels
  /// </summary>
  public int CellSize { get; }

  /// <summary>
  /// The values the layer defines, with their names and colors
  /// </summary>
  public IReadOnlyCollection<LDtkIntGridValue> Definitions => _definitions.Values;

  /// <summary>
  /// The value of a cell, 0 for an empty cell or one outside the grid
  /// </summary>
  /// <param name="x">The column</param>
  /// <param name="y">The row</param>
  public int this[int x, int y]
    => x >= 0 && y >= 0 && x < Width && y < Height ? Grid[y * Width + x] : 0;

  /// <summary>
  /// Constructor to build out a grid
  /// </summary>
  /// <param name="grid">The values, row by row</param>
  /// <param name="width">The number of cells across</param>
  /// <param name="height">The number of cells down</param>
  /// <param name="cellSize">The size of a cell, in pixels</param>
  /// <param name="definitions">The values the layer defines</param>
  public IntGrid(int[] grid, int width, int height, int cellSize, IEnumerable<LDtkIntGridValue>? definitions = null)
  {
    if (grid == null) throw new ArgumentNullException(nameof(grid), "Grid cannot be null");
    if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width), "Width must be greater than zero");
    if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height), "Height must be greater than zero");
    if (cellSize <= 0) throw new ArgumentOutOfRangeException(nameof(cellSize), "The cell size must be greater than zero");
    if (grid.Length != width * height) throw new ArgumentException("The grid must have a value for every cell", nameof(grid));

    Grid = grid;
    Width = width;
    Height = height;
    CellSize = cellSize;
    _definitions = (definitions ?? []).ToDictionary(x => x.Value);
  }

  /// <summary>
  /// The value of the cell under a point of the layer
  /// </summary>
  /// <param name="pixel">The point, in pixels from the layer's top left corner</param>
  /// <returns>Will return the value, 0 for an empty cell or a point outside the grid</returns>
  public int ValueAt(Vector2 pixel)
    => this[(int)MathF.Floor(pixel.X / CellSize), (int)MathF.Floor(pixel.Y / CellSize)];

  /// <summary>
  /// The definition of a value: its name, color and group
  /// </summary>
  /// <param name="value">The value</param>
  /// <returns>Will return the definition, or null for 0 or a value the layer does not define</returns>
  public LDtkIntGridValue? GetDefinition(int value)
    => _definitions.TryGetValue(value, out var definition) ? definition : null;

  /// <summary>
  /// If a cell holds the value with the given name
  /// </summary>
  /// <param name="x">The column</param>
  /// <param name="y">The row</param>
  /// <param name="identifier">The name of the value, such as Wall</param>
  public bool Is(int x, int y, string identifier)
    => GetDefinition(this[x, y])?.Identifier == identifier;
}
