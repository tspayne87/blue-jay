using BlueJay.Core;
using Microsoft.Xna.Framework;

namespace BlueJay.UI
{
  /// <summary>
  /// Style class meant to manipulate the appearance of UI elements
  /// </summary>
  /// <remarks>
  /// Values can come from three places, and each one has a single job:
  /// <list type="bullet">
  ///   <item><b>Entity lineage</b> (CSS-like inheritance): only the text properties <see cref="Font"/>, <see cref="TextureFont"/>,
  ///   <see cref="TextureFontSize"/>, <see cref="TextColor"/> and <see cref="TextAlign"/> are looked up through parent elements,
  ///   using <see cref="IEntityExtensions.GetStyle{T}"/>. Sizes, offsets, padding and the grid never inherit from parent elements.</item>
  ///   <item><see cref="Parent"/>: chains one style object to another. The text properties above (except TextAlign) fall back to it.</item>
  ///   <item><see cref="ChildStyle"/>: every property falls back to its parent style. This is how a hover style only overrides
  ///   what it sets and keeps everything else from the base style.</item>
  /// </list>
  /// </remarks>
  public class Style
  {

    /// <summary>
    /// The color of the text that should be used
    /// </summary>
    private Color? _textColor = null;

    /// <summary>
    /// The current number of grid columns the internals for this element should have
    /// </summary>
    private int? _gridColumns = null;

    /// <summary>
    /// The gap in pixels where each column should be rendered
    /// </summary>
    private Point? _columnGap = null;

    /// <summary>
    /// The column span this element should use in its parent elemenet
    /// </summary>
    private int? _columnSpan = null;

    /// <summary>
    /// The number of grid cells to skip before this element in its parent element
    /// </summary>
    /// <remarks>
    /// Skipped cells flow on to the next row like the elements themselves: in a 5 column grid, an element at column 2
    /// with an offset of 3 skips columns 2 to 4 and starts the next row at column 0. That makes an offset that reaches the
    /// end of the row a line break. An element that still does not fit where the skip ends starts the next row
    /// </remarks>
    private int? _columnOffset = null;

    /// <summary>
    /// The current basic sprite font name this element should use to render text
    /// </summary>
    private string? _font = null;

    /// <summary>
    /// The texture font that should be used to render text for this element
    /// </summary>
    private string? _textureFont = null;

    /// <summary>
    /// The texture font size that should be used when rendering the text element
    /// </summary>
    private int? _textureFontSize = null;

    /// <summary>
    /// The z-index of the element, determining its stacking order
    /// </summary>
    private int? _zIndex = null;

    /// <summary>
    /// The parent style that will determine certain styles
    /// </summary>
    private Style? _parent;

    /// <summary>
    /// The parent style that will determine certain styles
    /// </summary>
    public Style? Parent {
      get => _parent;
      set
      {
        var oldParent = _parent;
        _parent = value;
        if (WouldCreateCircularReference(this))
        {
          _parent = oldParent;
          throw new ArgumentException("Setting this parent would make the style its own ancestor", nameof(value));
        }
      }
    }

    /// <summary>
    /// The current width in pixels of the UI element
    /// </summary>
    public virtual int? Width { get; set; }

    /// <summary>
    /// The current width percentage of the UI element
    /// </summary>
    public virtual float? WidthPercentage { get; set; }

    /// <summary>
    /// The current height in pixels of the UI element
    /// </summary>
    public virtual int? Height { get; set; }

    /// <summary>
    /// The current height percentage of the UI element
    /// </summary>
    public virtual float? HeightPercentage { get; set; }

    /// <summary>
    /// The offset of this element for the top based on its parent position
    /// </summary>
    public virtual int? TopOffset { get; set; }

    /// <summary>
    /// The offset of this element for the left based on its parent position
    /// </summary>
    public virtual int? LeftOffset { get; set; }

    /// <summary>
    /// The padding this element should have around the contents of it
    /// </summary>
    public virtual Padding? Padding { get; set; }

    /// <summary>
    /// The horizontal alignment of where this element should exist
    /// </summary>
    public virtual HorizontalAlign? HorizontalAlign { get; set; }

    /// <summary>
    /// The veritcal alignment of where this element should exist
    /// </summary>
    public virtual VerticalAlign? VerticalAlign { get; set; }

    /// <summary>
    /// The type of position this element should use when determining offsets
    /// </summary>
    public virtual Position? Position { get; set; }

    /// <summary>
    /// The nine patch texture to render the rectangle for the background
    /// </summary>
    public virtual NinePatch? NinePatch { get; set; }

    /// <summary>
    /// The color of the text that should be used
    /// </summary>
    public virtual Color? TextColor { get => _textColor ?? _parent?.TextColor; set => _textColor = value; }

    /// <summary>
    /// The color of the background that should be used
    /// </summary>
    public virtual Color? BackgroundColor { get; set; }

    /// <summary>
    /// The alignment of the text that should be used
    /// </summary>
    public virtual TextAlign? TextAlign { get; set; }

    /// <summary>
    /// The alignment of the baseline for the text that should be used
    /// </summary>
    public virtual TextBaseline? TextBaseline { get; set; }

    /// <summary>
    /// How the height shold be handled
    /// </summary>
    public virtual HeightTemplate? HeightTemplate { get; set; }

    /// <summary>
    /// Configuration for how overflow should be handled
    /// </summary>
    public virtual Overflow? Overflow { get; set; }

    /// <summary>
    /// The current number of grid columns the internals for this element should have
    /// </summary>
    public virtual int GridColumns { get => _gridColumns ?? 1; set => _gridColumns = value; }

    /// <summary>
    /// The gap in pixels where each column should be rendered
    /// </summary>
    public virtual Point ColumnGap { get => _columnGap ?? Point.Zero; set => _columnGap = value; }

    /// <summary>
    /// The column span this element should use in its parent elemenet
    /// </summary>
    public virtual int ColumnSpan { get => _columnSpan ?? 1; set => _columnSpan = Math.Max(value, 0); }

    /// <summary>
    /// The number of grid cells to skip before this element in its parent element
    /// </summary>
    /// <remarks>
    /// Skipped cells flow on to the next row like the elements themselves: in a 5 column grid, an element at column 2
    /// with an offset of 3 skips columns 2 to 4 and starts the next row at column 0. That makes an offset that reaches the
    /// end of the row a line break. An element that still does not fit where the skip ends starts the next row
    /// </remarks>
    public virtual int ColumnOffset { get => _columnOffset ?? 0; set => _columnOffset = Math.Max(value, 0); }

    /// <summary>
    /// The current basic sprite font name this element should use to render text
    /// </summary>
    public virtual string? Font { get => _font ?? Parent?.Font; set => _font = value; }

    /// <summary>
    /// The texture font that should be used to render text for this element
    /// </summary>
    public virtual string? TextureFont { get => _textureFont ?? Parent?.TextureFont; set => _textureFont = value; }

    /// <summary>
    /// The z-index of the element, determining its stacking order
    /// </summary>
    public virtual int ZIndex { get => _zIndex ?? 0; set => _zIndex = value; }

    /// <summary>
    /// The texture font size that should be used when rendering the text element
    /// </summary>
    public virtual int? TextureFontSize { get => _textureFontSize ?? Parent?.TextureFontSize; set { if (value != null) _textureFontSize = Math.Max(value ?? 1, 1); else _textureFontSize = null; } }

    /// <summary>
    /// The grid column value set directly on this style, null if it was never set
    /// </summary>
    protected int? LocalGridColumns => _gridColumns;

    /// <summary>
    /// The column gap value set directly on this style, null if it was never set
    /// </summary>
    protected Point? LocalColumnGap => _columnGap;

    /// <summary>
    /// The column span value set directly on this style, null if it was never set
    /// </summary>
    protected int? LocalColumnSpan => _columnSpan;

    /// <summary>
    /// The column offset value set directly on this style, null if it was never set
    /// </summary>
    protected int? LocalColumnOffset => _columnOffset;

    /// <summary>
    /// The z-index set on this style itself, null when it was never set
    /// </summary>
    protected int? LocalZIndex => _zIndex;

    /// <summary>
    /// Helper method to determine if a circular refernce would happen
    /// </summary>
    /// <param name="t">The style we are determining if a circular refernce would happen</param>
    /// <returns>Will return true if a circular reference happens</returns>
    private bool WouldCreateCircularReference(Style t)
    {
      if (Parent == null) return false;
      if (Parent == t) return true;
      return Parent.WouldCreateCircularReference(t);
    }

    /// <summary>
    /// Helper method meant to merge a style into this style
    /// </summary>
    /// <param name="merge">The style we want to merge into this one</param>
    public void Merge(Style merge)
    {
      if (merge.Width != null) Width = merge.Width;
      if (merge.WidthPercentage != null) WidthPercentage = merge.WidthPercentage;
      if (merge.Height != null) Height = merge.Height;
      if (merge.HeightPercentage != null) HeightPercentage = merge.HeightPercentage;
      if (merge.TopOffset != null) TopOffset = merge.TopOffset;
      if (merge.LeftOffset != null) LeftOffset = merge.LeftOffset;
      if (merge.Padding != null) Padding = merge.Padding;
      if (merge.HorizontalAlign != null) HorizontalAlign = merge.HorizontalAlign;
      if (merge.VerticalAlign != null) VerticalAlign = merge.VerticalAlign;
      if (merge.Position != null) Position = merge.Position;
      if (merge.Overflow != null) Overflow = merge.Overflow;
      if (merge.NinePatch != null) NinePatch = merge.NinePatch;
      if (merge._textColor != null) TextColor = merge._textColor;
      if (merge.BackgroundColor != null) BackgroundColor = merge.BackgroundColor;
      if (merge.TextAlign != null) TextAlign = merge.TextAlign;
      if (merge.TextBaseline != null) TextBaseline = merge.TextBaseline;
      if (merge._gridColumns != null) GridColumns = merge._gridColumns.Value;
      if (merge._columnGap != null) ColumnGap = merge._columnGap.Value;
      if (merge._columnSpan != null) ColumnSpan = merge._columnSpan.Value;
      if (merge._columnOffset != null) ColumnOffset = merge._columnOffset.Value;
      if (merge._font != null) Font = merge._font;
      if (merge._textureFont != null) TextureFont = merge._textureFont;
      if (merge._textureFontSize != null) TextureFontSize = merge._textureFontSize;
      if (merge.HeightTemplate != null) HeightTemplate = merge.HeightTemplate;
      if (merge._zIndex != null) ZIndex = merge._zIndex.Value;
    }
  }
}
