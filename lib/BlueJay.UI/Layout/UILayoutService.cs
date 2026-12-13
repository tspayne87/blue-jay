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
  /// placed for <see cref="Systems.UIRenderingSystem"/>, which also draws backgrounds and nine patches straight from the
  /// current style: layout makes no textures. Hover changes that only change how an element looks (colors, nine patch) skip
  /// the layout, see <see cref="Repaint"/>.
  /// Element trees (each root with its descendants) do not affect each other, so a request that names an element lays out
  /// only that element's tree; the other trees keep their layout and only the draw order is rebuilt across all of them.
  /// A request without an element, or a new size, lays out every tree.
  /// The nodes and their child lists are pooled and reused by every layout, so once the UI has been laid out a layout of
  /// the same or a smaller UI makes no garbage for them.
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

      /// <summary>
      /// Sets the node up for an element, clearing everything a previous layout left on it
      /// </summary>
      public void Reset(IEntity entity, Style style, Node? parent)
      {
        Entity = entity;
        Style = style;
        Parent = parent;
        Children.Clear();
        Padding = style.Padding ?? Padding.Zero;
        IsAbsolute = style.Position == Position.Absolute;
        IsText = entity.Contains<TextAddon>();
        Grid = Point.Zero;
        Width = 0;
        Height = 0;
        CellWidth = 0;
        FieldWidth = 0;
        Offset = Point.Zero;
        RowTop = 0;
        ScreenPosition = Vector2.Zero;
        FittedText = string.Empty;
        TextSize = Vector2.Zero;
        Font = default;
        HasFont = false;
        InheritedFont = style.Font ?? parent?.InheritedFont;
        InheritedTextureFont = style.TextureFont ?? parent?.InheritedTextureFont;
        InheritedTextureFontSize = style.TextureFontSize ?? parent?.InheritedTextureFontSize;
        InheritedTextColor = style.TextColor ?? parent?.InheritedTextColor;
        InheritedTextAlign = style.TextAlign ?? parent?.InheritedTextAlign;
      }

      /// <summary>
      /// Lets go of the element, its style and the other nodes, so a pooled node keeps nothing alive between layouts
      /// </summary>
      public void Release()
      {
        Entity = null!;
        Style = null!;
        Parent = null;
        Children.Clear();
        FittedText = string.Empty;
        Font = default;
      }
    }

    /// <summary>
    /// The nodes of the current layout in tree order, parents before children. Reused between layouts
    /// </summary>
    private readonly List<Node> _nodes = new List<Node>();

    /// <summary>
    /// Every node made so far, handed out again by each layout so a layout makes no new nodes once the UI has been laid out
    /// </summary>
    private readonly List<Node> _pool = new List<Node>();

    /// <summary>
    /// The pool keeps up to this many nodes past the ones the last layout used, so a UI that shrinks hands memory back
    /// </summary>
    private const int SparePoolNodes = 256;

    /// <summary>
    /// Every entity on the UI layer, including inactive ones (hidden roots are skipped while building the layout)
    /// </summary>
    private readonly IQuery _all;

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
    /// Scratch list of every active element in tree order across all roots, the draw order is sorted from it
    /// </summary>
    private readonly List<IEntity> _treeOrder = new List<IEntity>();

    /// <summary>
    /// The active roots in the order the UI layer gives them, found again by every layout
    /// </summary>
    private readonly List<IEntity> _roots = new List<IEntity>();

    /// <summary>
    /// The elements of each laid out root in tree order with their z-index, kept so a layout of one root can rebuild the
    /// draw order without laying out the others
    /// </summary>
    private readonly Dictionary<IEntity, RootElements> _rootElements = new Dictionary<IEntity, RootElements>();

    /// <summary>
    /// Scratch list of roots that are gone, removed from <see cref="_rootElements"/> after a layout
    /// </summary>
    private readonly List<IEntity> _goneRoots = new List<IEntity>();

    /// <summary>
    /// The roots of the trees that changed since the last layout, only these trees are laid out again
    /// </summary>
    private readonly HashSet<IEntity> _dirty = new HashSet<IEntity>();

    /// <summary>
    /// Text elements whose text changed since the last update, refitted on their own when their size stays the same
    /// </summary>
    private readonly HashSet<IEntity> _textChanged = new HashSet<IEntity>();

    /// <summary>
    /// The size of the last layout request
    /// </summary>
    private Size? _size;

    /// <summary>
    /// If every root needs a layout. The first update always lays out everything, so elements added before the change
    /// listeners were registered are not missed
    /// </summary>
    private bool _allDirty = true;

    /// <summary>
    /// If a root may have been added, removed, shown or hidden since the last layout, so the roots must be found again.
    /// Otherwise a layout of some trees reuses the roots the last layout found
    /// </summary>
    private bool _rootsChanged = true;

    /// <summary>
    /// Counts the layouts, used to spot roots in <see cref="_rootElements"/> that a layout did not see
    /// </summary>
    private int _generation;

    /// <summary>
    /// If a layout has been requested and not run yet
    /// </summary>
    private bool _requested => _allDirty || _dirty.Count > 0;

    /// <summary>
    /// The elements of one root in tree order, and their z-index
    /// </summary>
    private sealed class RootElements
    {
      public readonly List<IEntity> Entities = new List<IEntity>();
      public readonly List<int> ZIndexes = new List<int>();
      public int Generation;
    }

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
    /// <param name="fonts">The font collection used to measure text</param>
    /// <param name="screen">The screen, used for the layout size until a UIUpdateEvent gives one</param>
    public UILayoutService(IQuery query, IFontCollection fonts, IScreenViewport screen)
    {
      _all = query.WhereLayer(UIStatic.LayerName).IncludeInactive();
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
      _allDirty = true;
    }

    /// <summary>
    /// Requests a layout of the tree an element belongs to, the other trees keep their layout. When the size changed
    /// every tree is laid out
    /// </summary>
    /// <param name="size">The size of the area the UI is laid out in</param>
    /// <param name="element">The element that changed</param>
    public void RequestLayout(Size size, IEntity element)
    {
      if (_size != size)
        RequestLayout(size);
      else
        RequestLayout(element);
    }

    /// <summary>
    /// Requests a layout of every tree at the last known size, it runs on the next layout update
    /// </summary>
    public void RequestLayout()
    {
      _allDirty = true;
    }

    /// <summary>
    /// Requests a layout of the tree an element belongs to at the last known size. Trees are laid out independently, so
    /// the other trees keep their layout
    /// </summary>
    /// <param name="element">The element that changed, its root is found now while its parents are still linked</param>
    public void RequestLayout(IEntity element)
    {
      var root = RootOf(element);

      // A change on a root itself may be the root being added, shown or hidden
      if (root == element)
        _rootsChanged = true;

      if (!_allDirty)
        _dirty.Add(root);
    }

    /// <summary>
    /// Finds the root of the tree an element belongs to
    /// </summary>
    private static IEntity RootOf(IEntity element)
    {
      var root = element;
      while (root.TryGetAddon<LineageAddon>(out var la) && la.Parent != null)
        root = la.Parent;
      return root;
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

      // The tree it leaves is laid out again. A removed root needs no layout, only to be dropped from the draw order
      var root = RootOf(entity);
      if (root != entity)
        RequestLayout(root);
      else
      {
        _dirty.Remove(entity);
        _rootElements.Remove(entity);
        _rootsChanged = true;
      }
    }

    /// <summary>
    /// Brings the text colors of an element and its descendants up to date with their current styles, without a layout.
    /// Used when hovering changes an element's style in color only: background colors are read when drawing, text colors
    /// are inherited down the tree so they are worked out again here
    /// </summary>
    /// <param name="entity">The element whose current style changed</param>
    public void Repaint(IEntity entity)
    {
      // A waiting layout of this element's tree works the colors out anyway
      if (_allDirty || (_dirty.Count > 0 && _dirty.Contains(RootOf(entity))))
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
    /// If moving from one style to another can change the layout: anything but the text color, the background color and the
    /// nine patch, which are all read when drawing. The z-index counts, since it decides the draw order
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
      if (_textChanged.Count > 0)
        UpdateTexts();

      if (_requested)
        Run(_size ?? new Size(_screen.Width, _screen.Height));
    }

    /// <summary>
    /// Asks for a text element to be refitted after its text changed. When the new text keeps the element the same size,
    /// only the text is refitted and placed, nothing else in its tree is laid out; otherwise its tree is laid out
    /// </summary>
    /// <param name="element">The text element whose text changed</param>
    public void RequestTextUpdate(IEntity element)
    {
      if (!_allDirty)
        _textChanged.Add(element);
    }

    /// <summary>
    /// Refits the changed texts that keep their element's size, and asks for a layout of the trees of the ones that do not
    /// </summary>
    private void UpdateTexts()
    {
      foreach (var element in _textChanged)
      {
        // A layout that is coming anyway fits the text too
        if (_allDirty)
          break;

        var root = RootOf(element);
        if (_dirty.Contains(root))
          continue;
        if (!TryRefitText(element))
          _dirty.Add(root);
      }
      _textChanged.Clear();
    }

    /// <summary>
    /// Refits and places the text of an element in its current bounds, the same way a layout would. Gives up when the
    /// element was never laid out, when its size can depend on its text and the new text needs a different height, or
    /// when anything else makes it unsure
    /// </summary>
    /// <param name="element">The text element whose text changed</param>
    /// <returns>Will return false when its tree needs a layout instead</returns>
    private bool TryRefitText(IEntity element)
    {
      if (!element.Active || element.Layer != UIStatic.LayerName
        || !element.TryGetAddon<TextAddon>(out _) || !element.TryGetAddon<StyleAddon>(out var sa)
        || !element.TryGetAddon<LineageAddon>(out var la) || la.Children.Count > 0
        || !element.TryGetAddon<BoundsAddon>(out var ba))
        return false;

      var style = sa.CurrentStyle;
      var bounds = ba.Bounds;

      // Stretched elements count their text height towards their parent's content height before they stretch
      if (bounds.Width <= 0 || style.HeightTemplate == HeightTemplate.Stretch)
        return false;

      var padding = style.Padding ?? Padding.Zero;
      var hasFont = UIFont.TryResolve(element, _fonts, out var font);
      var fitted = UITextRenderer.Fit(element, bounds.Width, padding, hasFont, font, out var size);

      // Without a set height the element is as tall as its text, see MeasureText and MeasureContentHeight
      if (style.Height == null && style.HeightPercentage == null)
      {
        var height = fitted.Length > 0 ? (int)Math.Ceiling(size.Y) + padding.TopBottom : padding.TopBottom;
        if (height != bounds.Height)
          return false;
      }

      UITextRenderer.Place(element, fitted, size, hasFont, font, padding, element.GetStyle(x => x.TextColor) ?? Color.Black,
        element.GetStyle(x => x.TextAlign) ?? TextAlign.Center, bounds.Width, bounds.Height);
      return true;
    }

    /// <summary>
    /// Lays out the requested element trees at the given size, every tree when the whole UI was asked for
    /// </summary>
    /// <param name="size">The size of the area the UI is laid out in</param>
    private void Run(Size size)
    {
      var full = _allDirty;
      var findRoots = full || _rootsChanged;
      _allDirty = false;
      _rootsChanged = false;
      _generation++;

      var nodes = BuildNodes(full, findRoots);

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

      // The draw order only changes when the roots or the elements of a laid out tree (or their z-index) did
      if (RecordRootElements(nodes) || findRoots)
        BuildDrawOrder();
      ReleaseNodes(full);
    }

    /// <summary>
    /// Finds the active roots, and flattens the trees to lay out into a list in tree order, parents before children.
    /// A tree is laid out when every tree is, when it was requested, or when it has no layout yet (a root shown again)
    /// </summary>
    /// <param name="full">If every tree is laid out</param>
    /// <param name="findRoots">If the roots are found again, otherwise the roots the last layout found are used</param>
    /// <returns>Will return the nodes in tree order, the list is reused by the next layout</returns>
    private List<Node> BuildNodes(bool full, bool findRoots)
    {
      _nodes.Clear();
      if (!findRoots)
      {
        foreach (var root in _roots)
          if (_dirty.Contains(root))
            AddNode(root, null, _nodes);
        _dirty.Clear();
        return _nodes;
      }

      _roots.Clear();
      foreach (var entity in _all)
      {
        if (!entity.Active || !entity.Contains<LineageAddon, StyleAddon>())
          continue;
        if (entity.GetAddon<LineageAddon>().Parent != null)
          continue;

        _roots.Add(entity);
        if (full || _dirty.Contains(entity) || !_rootElements.ContainsKey(entity))
          AddNode(entity, null, _nodes);
      }
      _dirty.Clear();
      return _nodes;
    }

    /// <summary>
    /// Remembers the elements of each tree that was laid out, in tree order with their z-index, so a later layout of
    /// another tree can still build the draw order. The nodes of one tree follow each other, starting with its root
    /// </summary>
    /// <returns>Will return true when a tree's elements or their z-indexes differ from what was recorded before</returns>
    private bool RecordRootElements(List<Node> nodes)
    {
      var changed = false;
      RootElements? current = null;
      var index = 0;
      for (var i = 0; i <= nodes.Count; ++i)
      {
        var node = i < nodes.Count ? nodes[i] : null;
        if (node == null || node.Parent == null)
        {
          // A tree is done, anything past what it has now was left over from its last layout
          if (current != null && current.Entities.Count > index)
          {
            current.Entities.RemoveRange(index, current.Entities.Count - index);
            current.ZIndexes.RemoveRange(index, current.ZIndexes.Count - index);
            changed = true;
          }
          if (node == null)
            break;

          if (!_rootElements.TryGetValue(node.Entity, out current))
          {
            current = new RootElements();
            _rootElements.Add(node.Entity, current);
            changed = true;
          }
          index = 0;
        }

        // Written over in place, so an unchanged tree is spotted without building a second list
        if (index < current!.Entities.Count)
        {
          if (current.Entities[index] != node.Entity || current.ZIndexes[index] != node.Style.ZIndex)
          {
            current.Entities[index] = node.Entity;
            current.ZIndexes[index] = node.Style.ZIndex;
            changed = true;
          }
        }
        else
        {
          current.Entities.Add(node.Entity);
          current.ZIndexes.Add(node.Style.ZIndex);
          changed = true;
        }
        index++;
      }
      return changed;
    }

    /// <summary>
    /// Clears the nodes once the layout is written to the entities, so removed elements are not kept alive by the pool,
    /// and trims the pool after a full layout when the UI got a lot smaller
    /// </summary>
    /// <param name="full">If every tree was laid out, only then is the node count the size of the whole UI</param>
    private void ReleaseNodes(bool full)
    {
      foreach (var node in _nodes)
        node.Release();

      var keep = _nodes.Count + SparePoolNodes;
      if (full && _pool.Count > keep)
        _pool.RemoveRange(keep, _pool.Count - keep);

      _nodes.Clear();
    }

    /// <summary>
    /// Adds an element and its active children to the node list
    /// </summary>
    private void AddNode(IEntity entity, Node? parent, List<Node> nodes)
    {
      // Nodes are handed out in order, so the next one in the pool is the first one this layout has not used
      if (nodes.Count == _pool.Count)
        _pool.Add(new Node());

      var node = _pool[nodes.Count];
      node.Reset(entity, entity.GetAddon<StyleAddon>().CurrentStyle, parent);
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
    /// Writes the layout to the entity and places its text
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
      if (entity.Contains<LayoutAddon>()) entity.Update(la);
      else entity.Add(la);

      if (node.IsText)
        PlaceText(node);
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
    private void BuildDrawOrder()
    {
      _order.Clear();
      _treeOrder.Clear();
      foreach (var root in _roots)
      {
        if (!_rootElements.TryGetValue(root, out var elements))
          continue;

        elements.Generation = _generation;
        for (var i = 0; i < elements.Entities.Count; ++i)
        {
          _order.Add((elements.ZIndexes[i], _treeOrder.Count));
          _treeOrder.Add(elements.Entities[i]);
        }
      }

      // List.Sort is not stable, so the tree index breaks ties to keep tree order within a z-index
      _order.Sort();

      _drawOrder.Clear();
      foreach (var (_, index) in _order)
        _drawOrder.Add(_treeOrder[index]);
      _treeOrder.Clear();

      // Roots that were hidden or removed are not kept
      foreach (var (root, elements) in _rootElements)
        if (elements.Generation != _generation)
          _goneRoots.Add(root);
      foreach (var root in _goneRoots)
        _rootElements.Remove(root);
      _goneRoots.Clear();
    }
  }
}
