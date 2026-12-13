using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.UI.Addons;
using BlueJay.UI.Rendering;
using BlueJay.Utils;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Layout
{
  /// <summary>
  /// Lays out every UI element in one pass over the element trees, then keeps the draw order used by rendering and hit testing
  /// </summary>
  /// <remarks>
  /// Layout is requested (by a UIUpdateEvent, a hover change, or an element being added, removed, shown or hidden) and runs at
  /// most once per frame from <see cref="Systems.UILayoutSystem"/>. Each run flattens the active element trees into a list in
  /// tree order (parents before children) and then runs ordered steps over that list: grid cells, widths, style heights, text,
  /// content heights (children before parents), stretch, percentage heights again, then positions. Every step is linear in
  /// the number of elements: work shared by siblings (stretch, row tops) is done once per parent. Text is not drawn here, only
  /// placed for <see cref="Systems.UIRenderingSystem"/>; the only texture layout makes is a nine patch background, and only
  /// when its nine patch or size changed. Hover changes that only change colors skip the layout, see <see cref="Repaint"/>.
  /// </remarks>
  internal class UILayoutService
  {
    /// <summary>
    /// One active element in the current layout
    /// </summary>
    private sealed class Node
    {
      public IEntity Entity = null!;
      public Style Style = null!;
      public Node? Parent;
      public readonly List<Node> Children = new List<Node>();
      public Padding Padding;
      public bool IsAbsolute;
      public bool IsText;
      public Point Grid;
      public int Width;
      public int Height;
      public int CellWidth;
      public int FieldWidth;
      public Point Offset;
      public int RowTop;
      public Vector2 ScreenPosition;
      public string FittedText = string.Empty;
      public Vector2 TextSize;
      public UIFont Font;
      public bool HasFont;

      // Text styles inherited down the element tree, the same values IEntityExtensions.GetStyle finds by walking up
      public string? InheritedFont;
      public string? InheritedTextureFont;
      public int? InheritedTextureFontSize;
      public Color? InheritedTextColor;
      public TextAlign? InheritedTextAlign;
    }

    /// <summary>
    /// Every entity on the UI layer, including inactive ones (hidden roots are skipped while building the layout)
    /// </summary>
    private readonly IQuery _all;

    /// <summary>
    /// The renderer used to create nine patch backgrounds
    /// </summary>
    private readonly IUITextureRenderer _renderer;

    /// <summary>
    /// The font collection used to measure and draw text
    /// </summary>
    private readonly IFontCollection _fonts;

    /// <summary>
    /// The screen, used for the layout size until a UIUpdateEvent gives one
    /// </summary>
    private readonly IScreenViewport _screen;

    /// <summary>
    /// The active elements in draw order, back to front
    /// </summary>
    private readonly List<IEntity> _drawOrder = new List<IEntity>();

    /// <summary>
    /// Scratch list used to sort the draw order, reused between layouts
    /// </summary>
    private readonly List<(int ZIndex, int Index)> _order = new List<(int ZIndex, int Index)>();

    /// <summary>
    /// The size of the last layout request
    /// </summary>
    private Size? _size;

    /// <summary>
    /// If a layout has been requested and not run yet. The first update always lays out, so elements added before the
    /// change listeners were registered are not missed
    /// </summary>
    private bool _requested = true;

    /// <summary>
    /// The active elements in draw order, back to front: tree order, then stably sorted by z-index
    /// </summary>
    public IReadOnlyList<IEntity> DrawOrder => _drawOrder;

    /// <summary>
    /// If a layout is waiting to run
    /// </summary>
    public bool IsLayoutRequested => _requested;

    /// <summary>
    /// Constructor to build out the layout service
    /// </summary>
    /// <param name="query">The query used to find the UI entities</param>
    /// <param name="renderer">The renderer used to create nine patch backgrounds</param>
    /// <param name="fonts">The font collection used to measure text</param>
    /// <param name="screen">The screen, used for the layout size until a UIUpdateEvent gives one</param>
    public UILayoutService(IQuery query, IUITextureRenderer renderer, IFontCollection fonts, IScreenViewport screen)
    {
      _all = query.WhereLayer(UIStatic.LayerName).IncludeInactive();
      _renderer = renderer;
      _fonts = fonts;
      _screen = screen;
    }

    /// <summary>
    /// Requests a layout at the given size, it runs on the next layout update
    /// </summary>
    /// <param name="size">The size of the area the UI is laid out in</param>
    public void RequestLayout(Size size)
    {
      _size = size;
      _requested = true;
    }

    /// <summary>
    /// Requests a layout at the last known size, it runs on the next layout update
    /// </summary>
    public void RequestLayout()
    {
      _requested = true;
    }

    /// <summary>
    /// Finds the element a pointer is over: the top-most active element in draw order that contains the point.
    /// Text is never hit, so pointers land on the element that holds the text
    /// </summary>
    /// <param name="point">The screen point to test</param>
    /// <returns>Will return the element under the point, null when there is none</returns>
    public IEntity? HitTest(Vector2 point)
    {
      for (var i = _drawOrder.Count - 1; i >= 0; --i)
      {
        var entity = _drawOrder[i];
        if (!entity.Active || entity.Contains<TextAddon>())
          continue;

        var position = entity.GetAddon<PositionAddon>().Position;
        var bounds = entity.GetAddon<BoundsAddon>().Bounds;
        if (new Rectangle((int)position.X, (int)position.Y, bounds.Width, bounds.Height).Contains(point))
          return entity;
      }
      return null;
    }

    /// <summary>
    /// Stops drawing and hit testing an entity that is being removed, before the next layout runs
    /// </summary>
    /// <param name="entity">The entity being removed</param>
    public void Forget(IEntity entity)
    {
      _drawOrder.Remove(entity);
      _requested = true;
    }

    /// <summary>
    /// Brings the text colors of an element and its descendants up to date with their current styles, without a layout.
    /// Used when hovering changes an element's style in color only: background colors are read when drawing, text colors
    /// are inherited down the tree so they are worked out again here
    /// </summary>
    /// <param name="entity">The element whose current style changed</param>
    public void Repaint(IEntity entity)
    {
      // A waiting layout works the colors out anyway
      if (_requested)
        return;

      var parent = entity.TryGetAddon<LineageAddon>(out var la) ? la.Parent : null;
      Repaint(entity, parent?.GetStyle(x => x.TextColor));
    }

    /// <summary>
    /// Works out the text color of an element from what it inherits, and passes it on to its children
    /// </summary>
    private static void Repaint(IEntity entity, Color? inherited)
    {
      if (!entity.TryGetAddon<StyleAddon>(out var sa))
        return;

      var color = sa.CurrentStyle.TextColor ?? inherited;
      if (entity.TryGetAddon<TextAddon>(out var txt) && txt.DrawColor != (color ?? Color.Black))
      {
        txt.DrawColor = color ?? Color.Black;
        entity.Update(txt);
      }

      if (entity.TryGetAddon<LineageAddon>(out var la))
        foreach (var child in la.Children)
          Repaint(child, color);
    }

    /// <summary>
    /// If moving from one style to another can change the layout: anything but the text and background colors. Nine patches
    /// count too, since their background is drawn during layout, and so does the z-index, since it decides the draw order
    /// </summary>
    /// <param name="from">The style the element is showing</param>
    /// <param name="to">The style the element is about to show</param>
    /// <returns>Will return false when only colors differ, so a repaint is enough</returns>
    public static bool ChangesLayout(Style from, Style to)
      => from.Width != to.Width
        || from.WidthPercentage != to.WidthPercentage
        || from.Height != to.Height
        || from.HeightPercentage != to.HeightPercentage
        || from.TopOffset != to.TopOffset
        || from.LeftOffset != to.LeftOffset
        || from.Padding != to.Padding
        || from.HorizontalAlign != to.HorizontalAlign
        || from.VerticalAlign != to.VerticalAlign
        || from.Position != to.Position
        || !ReferenceEquals(from.NinePatch, to.NinePatch)
        || from.TextAlign != to.TextAlign
        || from.TextBaseline != to.TextBaseline
        || from.HeightTemplate != to.HeightTemplate
        || from.Overflow != to.Overflow
        || from.GridColumns != to.GridColumns
        || from.ColumnGap != to.ColumnGap
        || from.ColumnSpan != to.ColumnSpan
        || from.ColumnOffset != to.ColumnOffset
        || from.Font != to.Font
        || from.TextureFont != to.TextureFont
        || from.TextureFontSize != to.TextureFontSize
        || from.ZIndex != to.ZIndex;

    /// <summary>
    /// Runs the layout if one was requested. Adding, removing, showing and hiding UI entities request one through
    /// <see cref="Events.EventListeners.UILayerChangeEventListener"/> and
    /// <see cref="Events.EventListeners.UIActiveChangeEventListener"/>, so an unchanged UI costs nothing here
    /// </summary>
    public void Update()
    {
      if (_requested)
      {
        _requested = false;
        Run(_size ?? new Size(_screen.Width, _screen.Height));
      }
    }

    /// <summary>
    /// Lays out every active element tree at the given size
    /// </summary>
    /// <param name="size">The size of the area the UI is laid out in</param>
    private void Run(Size size)
    {
      var nodes = BuildNodes();

      foreach (var node in nodes)
        if (node.Parent == null || node.Children.Count > 0)
          AssignGridCells(node, nodes);

      foreach (var node in nodes)
        MeasureWidth(node, size);

      foreach (var node in nodes)
        ApplyStyleHeight(node, size);

      foreach (var node in nodes)
        MeasureText(node);

      for (var i = nodes.Count - 1; i >= 0; --i)
        MeasureContentHeight(nodes[i]);

      foreach (var node in nodes)
        if (node.Children.Count > 0)
          ApplyStretch(node);

      // Percentage heights run again now that every parent has its final height
      foreach (var node in nodes)
        ApplyStyleHeight(node, size);

      foreach (var node in nodes)
      {
        if (node.Children.Count > 0)
          PlaceRows(node);
        Arrange(node, size);
      }

      foreach (var node in nodes)
        Commit(node);

      BuildDrawOrder(nodes);
    }

    /// <summary>
    /// Flattens the active element trees into a list in tree order, parents before children
    /// </summary>
    /// <returns>Will return the nodes in tree order</returns>
    private List<Node> BuildNodes()
    {
      var nodes = new List<Node>();
      foreach (var entity in _all)
      {
        if (!entity.Active || !entity.Contains<LineageAddon, StyleAddon>())
          continue;
        if (entity.GetAddon<LineageAddon>().Parent == null)
          AddNode(entity, null, nodes);
      }
      return nodes;
    }

    /// <summary>
    /// Adds an element and its active children to the node list
    /// </summary>
    private void AddNode(IEntity entity, Node? parent, List<Node> nodes)
    {
      var style = entity.GetAddon<StyleAddon>().CurrentStyle;
      var node = new Node()
      {
        Entity = entity,
        Style = style,
        Parent = parent,
        Padding = style.Padding ?? Padding.Zero,
        IsAbsolute = style.Position == Position.Absolute,
        IsText = entity.Contains<TextAddon>(),
        InheritedFont = style.Font ?? parent?.InheritedFont,
        InheritedTextureFont = style.TextureFont ?? parent?.InheritedTextureFont,
        InheritedTextureFontSize = style.TextureFontSize ?? parent?.InheritedTextureFontSize,
        InheritedTextColor = style.TextColor ?? parent?.InheritedTextColor,
        InheritedTextAlign = style.TextAlign ?? parent?.InheritedTextAlign,
      };
      parent?.Children.Add(node);
      nodes.Add(node);

      foreach (var child in entity.GetAddon<LineageAddon>().Children)
        if (child.Active && child.Contains<LineageAddon, StyleAddon>())
          AddNode(child, node, nodes);
    }

    /// <summary>
    /// Places the children of a node into grid cells, honoring column span and offset and wrapping to new rows.
    /// Roots are always in cell 0, 0
    /// </summary>
    private static void AssignGridCells(Node node, List<Node> nodes)
    {
      if (node.Parent == null)
        node.Grid = Point.Zero;

      var columns = node.Style.GridColumns;
      var cursor = Point.Zero;
      foreach (var child in node.Children)
      {
        if (child.IsAbsolute)
        { // Absolute elements are placed by offsets and alignment, they do not take a cell
          child.Grid = cursor;
          continue;
        }

        // Skipped cells flow on to the next row, see Style.ColumnOffset
        cursor.X += Math.Min(child.Style.ColumnOffset, columns);
        if (cursor.X >= columns)
        {
          cursor.X -= columns;
          cursor.Y++;
        }

        var span = Math.Min(child.Style.ColumnSpan, columns);
        if (cursor.X + span > columns)
        {
          cursor.X = 0;
          cursor.Y++;
        }

        child.Grid = cursor;
        cursor.X += span;
      }
    }

    /// <summary>
    /// The content area of the parent of a node, or the layout size for a root
    /// </summary>
    private static (int Width, int Height) ParentContent(Node node, Size size)
      => node.Parent == null
        ? (size.Width, size.Height)
        : (node.Parent.Width - node.Parent.Padding.LeftRight, node.Parent.Height - node.Parent.Padding.TopBottom);

    /// <summary>
    /// Works out the cell width and field width (the cells the node spans) and the node width
    /// </summary>
    private static void MeasureWidth(Node node, Size size)
    {
      var (parentWidth, _) = ParentContent(node, size);
      var columns = node.Parent?.Style.GridColumns ?? 1;
      var gap = node.Parent?.Style.ColumnGap ?? Point.Zero;
      var span = Math.Min(node.Style.ColumnSpan, columns);

      node.CellWidth = (parentWidth - ((columns - 1) * gap.X)) / columns;
      node.FieldWidth = (node.CellWidth * span) + ((span - 1) * gap.X);

      if (node.Style.Width != null) node.Width = node.Style.Width.Value;
      else if (node.Style.WidthPercentage != null) node.Width = (int)Math.Floor(node.FieldWidth * node.Style.WidthPercentage.Value);
      else node.Width = node.FieldWidth;
      node.Width = Math.Max(node.Width, 0);
    }

    /// <summary>
    /// Applies a fixed or percentage height from the style
    /// </summary>
    private static void ApplyStyleHeight(Node node, Size size)
    {
      var (_, parentHeight) = ParentContent(node, size);
      if (node.Style.Height != null) node.Height = Math.Max(node.Style.Height.Value, 0);
      else if (node.Style.HeightPercentage != null) node.Height = Math.Max((int)Math.Floor(parentHeight * node.Style.HeightPercentage.Value), 0);
    }

    /// <summary>
    /// Fits text into the width of the node, and sizes the node to the text when no height was given
    /// </summary>
    private void MeasureText(Node node)
    {
      if (!node.IsText || node.Width <= 0)
        return;

      node.HasFont = UIFont.TryResolve(node.InheritedFont, node.InheritedTextureFont, node.InheritedTextureFontSize, _fonts, out node.Font);
      node.FittedText = UITextRenderer.Fit(node.Entity, node.Width, node.Padding, node.HasFont, node.Font, out node.TextSize);

      if (node.Height == 0 && node.FittedText.Length > 0)
        node.Height = (int)Math.Ceiling(node.TextSize.Y) + node.Padding.TopBottom;
    }

    /// <summary>
    /// Sizes a node without a height to its children: the tallest element of each row, the row gaps and the padding
    /// </summary>
    private static void MeasureContentHeight(Node node)
    {
      if (node.Height != 0)
        return;

      if (node.Children.Count == 0)
      {
        node.Height = node.Padding.TopBottom;
        return;
      }

      var height = 0;
      var rowHeight = 0;
      var row = 0;
      foreach (var child in node.Children)
      {
        if (child.IsAbsolute)
          continue;

        if (child.Grid.Y != row)
        {
          height += rowHeight;
          rowHeight = 0;
          row = child.Grid.Y;
        }
        rowHeight = Math.Max(rowHeight, child.Height);
      }
      height += rowHeight;

      node.Height = height + node.Padding.TopBottom + (row * node.Style.ColumnGap.Y);
    }

    /// <summary>
    /// Splits the height the other rows leave in a parent between its stretched children, walking the children once
    /// </summary>
    private static void ApplyStretch(Node parent)
    {
      var stretched = 0;
      var height = 0;
      var rowHeight = 0;
      var row = 0;
      foreach (var child in parent.Children)
      {
        if (child.IsAbsolute)
          continue;

        if (child.Style.HeightTemplate == HeightTemplate.Stretch)
        {
          stretched++;
          continue;
        }

        if (child.Grid.Y != row)
        {
          height += rowHeight;
          rowHeight = 0;
          row = child.Grid.Y;
        }
        rowHeight = Math.Max(rowHeight, child.Height);
      }
      height += rowHeight;

      if (stretched == 0)
        return;

      var parentHeight = parent.Height - parent.Padding.TopBottom;
      var share = Math.Max((parentHeight - height - (row * parent.Style.ColumnGap.Y)) / stretched, 0);
      foreach (var child in parent.Children)
        if (!child.IsAbsolute && child.Style.HeightTemplate == HeightTemplate.Stretch)
          child.Height = share;
    }

    /// <summary>
    /// Works out the top of each child's row in one walk over the children: every row above adds its tallest element
    /// and the row gap
    /// </summary>
    private static void PlaceRows(Node parent)
    {
      var gap = parent.Style.ColumnGap.Y;
      var y = 0;
      var row = 0;
      var rowHeight = 0;
      foreach (var child in parent.Children)
      {
        if (child.IsAbsolute)
          continue;

        if (child.Grid.Y != row)
        {
          y += rowHeight + gap;
          rowHeight = 0;
          row = child.Grid.Y;
        }
        child.RowTop = y;
        rowHeight = Math.Max(rowHeight, child.Height);
      }
    }

    /// <summary>
    /// Places the node inside its parent's content area: its grid row and column, then offsets or alignment.
    /// The screen position adds the parent's screen position and padding
    /// </summary>
    private static void Arrange(Node node, Size size)
    {
      var (_, parentHeight) = ParentContent(node, size);
      var gap = node.Parent?.Style.ColumnGap ?? Point.Zero;
      var x = 0;
      var y = 0;

      if (!node.IsAbsolute && node.Parent != null)
      {
        if (node.Style.TopOffset == null)
          y = node.RowTop; // Worked out for every child of the parent by PlaceRows

        if (node.Style.LeftOffset == null)
          x = (node.CellWidth * node.Grid.X) + (node.Grid.X * gap.X);
      }

      if (node.Style.TopOffset != null) y = node.Style.TopOffset.Value;
      else if (node.Style.VerticalAlign == VerticalAlign.Center) y += (parentHeight - node.Height) / 2;
      else if (node.Style.VerticalAlign == VerticalAlign.Bottom) y += parentHeight - node.Height;

      if (node.Style.LeftOffset != null) x = node.Style.LeftOffset.Value;
      else if (node.Style.HorizontalAlign == HorizontalAlign.Center) x += (node.FieldWidth - node.Width) / 2;
      else if (node.Style.HorizontalAlign == HorizontalAlign.Right) x += node.FieldWidth - node.Width;

      node.Offset = new Point(x, y);
      node.ScreenPosition = node.Parent == null
        ? new Vector2(x, y)
        : node.Parent.ScreenPosition + new Vector2(node.Parent.Padding.Left + x, node.Parent.Padding.Top + y);
    }

    /// <summary>
    /// Writes the layout to the entity, keeps its nine patch background in step and places its text
    /// </summary>
    private void Commit(Node node)
    {
      var entity = node.Entity;

      var ba = entity.GetAddon<BoundsAddon>();
      ba.Bounds = new Rectangle(node.Offset.X, node.Offset.Y, node.Width, node.Height);
      entity.Update(ba);

      var pa = entity.GetAddon<PositionAddon>();
      pa.Position = node.ScreenPosition;
      entity.Update(pa);

      var la = entity.TryGetAddon<LayoutAddon>(out var existing) ? existing : new LayoutAddon();
      la.GridPosition = node.Grid;
      UpdateBackground(node, ref la);
      if (entity.Contains<LayoutAddon>()) entity.Update(la);
      else entity.Add(la);

      if (node.IsText)
        PlaceText(node);
    }

    /// <summary>
    /// Keeps the cached nine patch texture in step with the style, plain background colors are drawn directly
    /// </summary>
    private void UpdateBackground(Node node, ref LayoutAddon la)
    {
      var ninePatch = node.Style.NinePatch;
      var size = new Point(node.Width, node.Height);
      if (ninePatch == null || size.X <= 0 || size.Y <= 0)
      {
        la.DisposeBackground();
        return;
      }

      if (la.Background != null && la.BackgroundNinePatch == ninePatch && la.BackgroundSize == size)
        return;

      la.DisposeBackground();
      la.Background = _renderer.RenderBackground(ninePatch, null, size.X, size.Y);
      la.BackgroundNinePatch = ninePatch;
      la.BackgroundSize = size;
    }

    /// <summary>
    /// Sets what the rendering system draws for the text: the fitted text, where, in what color and font
    /// </summary>
    private static void PlaceText(Node node)
      => UITextRenderer.Place(node.Entity, node.FittedText, node.TextSize, node.HasFont, node.Font, node.Padding,
        node.InheritedTextColor ?? Color.Black, node.InheritedTextAlign ?? TextAlign.Center, node.Width, node.Height);

    /// <summary>
    /// Builds the draw order: tree order, stably sorted by z-index so later elements draw on top of earlier ones
    /// </summary>
    private void BuildDrawOrder(List<Node> nodes)
    {
      _order.Clear();
      for (var i = 0; i < nodes.Count; ++i)
        _order.Add((nodes[i].Style.ZIndex, i));

      // List.Sort is not stable, so the tree index breaks ties to keep tree order within a z-index
      _order.Sort();

      _drawOrder.Clear();
      foreach (var (_, index) in _order)
        _drawOrder.Add(nodes[index].Entity);
    }
  }
}
