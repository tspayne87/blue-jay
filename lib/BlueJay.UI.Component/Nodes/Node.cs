using BlueJay.Common.Events.Keyboard;
using BlueJay.Common.Events.Mouse;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.UI.Addons;
using BlueJay.UI.Component.Elements.Attributes;
using BlueJay.UI.Component.Events;
using BlueJay.UI.Component.Reactivity;
using BlueJay.UI.Events;
using BlueJay.Utils;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System.Collections;
using System.Reflection;
using static BlueJay.Common.Events.Mouse.MouseEvent;

namespace BlueJay.UI.Component.Nodes
{
  /// <summary>
  /// Abstract node of all other nodes and how the internals are bound to the underlinging entities
  /// </summary>
  internal abstract class Node : INode
  {
    /// <summary>
    /// The screen viewport to get dimensions of the game screen
    /// </summary>
    private readonly IScreenViewport _screen;

    /// <summary>
    /// The internal event queue to send various events too
    /// </summary>
    private readonly IEventQueue _eventQueue;

    /// <summary>
    /// The parent node
    /// </summary>
    private Node? _parent;

    /// <summary>
    /// The attributes that have been attached to this node
    /// </summary>
    public List<UIElementAttribute> Attributes { get; }

    /// <summary>
    /// The children that exist for this node
    /// </summary>
    public List<Node> Children { get; private set; }

    /// <summary>
    /// The list of UIEntities that exist for this node
    /// </summary>
    public List<UIEntity>? UIEntities { get; private set; }

    /// <summary>
    /// Helper method to get all the event attributes found in the attributes
    /// </summary>
    public IEnumerable<EventAttribute> EventAttributes => Known.Events;

    /// <summary>
    /// The attributes this node looks up for every element it builds, found once instead of searched for every element
    /// </summary>
    private sealed class KnownAttributes
    {
      public readonly int Count;
      public readonly ForAttribute? For;
      public readonly IfAttribute? If;
      public readonly RefAttribute? Ref;
      public readonly StyleAttribute? Style;
      public readonly EventAttribute[] Events;

      public KnownAttributes(List<UIElementAttribute> attributes)
      {
        Count = attributes.Count;
        var events = new List<EventAttribute>();
        foreach (var attribute in attributes)
        {
          switch (attribute)
          {
            case ForAttribute f: For ??= f; break;
            case IfAttribute i: If ??= i; break;
            case RefAttribute r: Ref ??= r; break;
            case StyleAttribute s: Style ??= s; break;
            case EventAttribute e: events.Add(e); break;
          }
        }
        Events = events.ToArray();
      }
    }

    /// <summary>
    /// The found attributes, worked out again when attributes are added
    /// </summary>
    private KnownAttributes? _known;

    /// <summary>
    /// The attributes this node looks up for every element it builds
    /// </summary>
    private KnownAttributes Known
      => _known != null && _known.Count == Attributes.Count ? _known : (_known = new KnownAttributes(Attributes));

    /// <summary>
    /// The node scope that exists for this node
    /// </summary>
    public NodeScope Scope { get; set; }

    /// <summary>
    /// The current root component that exists on this node
    /// </summary>
    public UIComponent? RootComponent => Scope.RootComponent;

    /// <summary>
    /// The current parent that exists for this node
    /// </summary>
    public Node? Parent
    {
      get => _parent;
      set
      {
        if (_parent != null)
        {
          _parent.Children.Remove(this);
          _parent._childrenVersion++;
        }

        _parent = value;
        if (_parent != null)
        {
          _parent.Children.Add(this);
          _parent._childrenVersion++;
        }
      }
    }

    /// <summary>
    /// Counts changes to <see cref="Children"/>, so a cached <see cref="TemplateIndex"/> knows when it is stale
    /// </summary>
    private int _childrenVersion;

    /// <summary>
    /// The cached template index and the parent's children version it was worked out at
    /// </summary>
    private (int Index, int Version)? _templateIndex;

    /// <summary>
    /// Where this node sits among its template siblings, -1 for a node without a parent. Cached, since elements are put in
    /// template order often and templates rarely change
    /// </summary>
    public int TemplateIndex
    {
      get
      {
        if (_parent == null)
          return -1;
        if (_templateIndex is not { } cached || cached.Version != _parent._childrenVersion)
          _templateIndex = cached = (_parent.Children.IndexOf(this), _parent._childrenVersion);
        return cached.Index;
      }
    }

    /// <summary>
    /// Constructor to build out a basic node
    /// </summary>
    /// <param name="scope">The node scope that this node currently is attached too</param>
    /// <param name="attributes">The attributes that this node has</param>
    public Node(NodeScope scope, List<UIElementAttribute> attributes)
    {
      Scope = scope;
      _screen = scope.Services.Screen;
      _eventQueue = scope.Services.Events;

      UIEntities = null;
      // The attributes come from a shared template, the node gets its own list since component elements add to it
      Attributes = new List<UIElementAttribute>(attributes);
      Children = new List<Node>();
    }

    /// <inheritdoc />
    public void GenerateUI(Style? style = null)
    {
      style = style ?? new Style();
      GenerateUI(style, null, null);
    }

    /// <summary>
    /// Basic method meant to create an entity and return a list of UIEntities generated by the node
    /// </summary>
    /// <param name="style">The current style that should be attached to this UIEntity</param>
    /// <param name="parent">The current parent UIEntity when generating this entity</param>
    /// <param name="scope">The current node scope for this entity</param>
    /// <returns>Will return a list of generated entities</returns>
    protected abstract List<UIEntity>? AddEntity(Style style, UIEntity? parent, Dictionary<string, object>? scope);

    /// <summary>
    /// Helper method meant to trigger a UI event based on the size of the screen
    /// </summary>
    /// <param name="element">The element that changed, only its tree is laid out again. Null lays out every tree</param>
    protected void TriggerUIUpdate(IEntity? element)
      => _eventQueue.DispatchEvent(new UIUpdateEvent() { Size = new Size(_screen.Width, _screen.Height), Element = element });

    /// <summary>
    /// Helper method meant to generate a UIEntity with a list of disposables
    /// </summary>
    /// <param name="entity">The entity that was generating in the game that should be attached to the UIEntity object</param>
    /// <param name="disposables">The disposables that were generated to update the entity that was created</param>
    /// <returns>Will return a created UIEntity based on the entity and disposables</returns>
    protected UIEntity CreateUIElement(IEntity entity, List<IDisposable>? disposables = null)
      => new UIEntity(Scope.Services.Entities, this, entity, disposables ?? new List<IDisposable>());

    /// <summary>
    /// Internal method meant to generate the UI and bind various elements to the UI element that is returned
    /// </summary>
    /// <param name="style">The current style we need to attach to these UI elements</param>
    /// <param name="parent">The current parent UIEntity that should be attached to create a tree structure for UIEntities</param>
    /// <param name="scope">The current scope for this UI element</param>
    /// <exception cref="ArgumentException">Is thrown if both if and for attribute exist on this node</exception>
    /// <exception cref="ArgumentNullException">Will return this if the instatiated component could not be found</exception>
    private void GenerateUI(Style style, UIEntity? parent = null, Dictionary<string, object>? scope = null)
    {
      var known = Known;
      var forAttribute = known.For;
      var ifAttribute = known.If;

      if (ifAttribute != null && forAttribute != null)
        throw new ArgumentException("Both if and for attributes cannot be on same element"); // TODO: Figure out a good way to have both for and if attributes working

      UIEntities = null;
      if (ifAttribute != null)
      {
        if (parent?.ScopeKey == null)
          throw new ArgumentNullException("Component");

        // The elements this if shows for this parent, a node can be generated for many parents (one per loop item)
        List<UIEntity>? shown = null;

        /// Helper callback to process the if attribute based on if it has a reactive element or not
        var process = () =>
        {
          var updated = ifAttribute.GetValue(Scope, parent, null, scope);
          var hasUpdate = false;
          if (updated is bool boolValue)
          {
            if (boolValue)
            {
              if (shown == null)
              {
                shown = BuildAndAddEntity(style, parent, scope);
                hasUpdate = true;
              }
            }
            else
            {
              if (shown != null)
              {
                foreach (var item in shown)
                  if (item != null)
                    RemoveElement(item);
                hasUpdate = true;
                shown = null;
              }
            }

            UIEntities = shown;
            if (hasUpdate)
            {
              parent?.OrderChildren();
              TriggerUIUpdate(parent?.Entity);
            }
          }
        };

        WatchAndProcess(ifAttribute.GetReactiveProperties(Scope, parent, null, scope), parent, _ => process());
        return;
      }

      if (forAttribute != null)
      {
        if (parent?.ScopeKey == null)
          throw new ArgumentNullException("Component");

        // The elements this loop shows for this parent, one list per item in item order, and all of them in one list. A node
        // can be generated for many parents (one per item of an outer loop), so these belong to this parent
        var rows = new List<List<UIEntity>>();
        var shown = new List<UIEntity>();

        var process = (ReactiveEvent? evt) =>
        {
          var list = forAttribute.GetValue(Scope, parent, null, scope) as IEnumerable;
          if (list == null)
            throw new ArgumentNullException("Could not create for loop since value is not an IEnumerable");

          // A change to one item of the collection being looped over only touches that item's elements
          if (!PatchRow(rows, shown, evt, list, style, parent, scope, forAttribute.ScopeName))
          {
            foreach (var row in rows)
              foreach (var item in row)
                RemoveElement(item);
            rows.Clear();
            shown.Clear();

            foreach (var item in list)
            {
              var row = BuildAndAddEntity(style, parent, ItemScope(scope, forAttribute.ScopeName, item));
              rows.Add(row);
              shown.AddRange(row);
            }
          }

          UIEntities = shown;
          parent.OrderChildren();
          TriggerUIUpdate(parent.Entity);
        };

        WatchAndProcess(forAttribute.GetReactiveProperties(Scope, parent, null, scope), parent, process);
        return;
      }

      UIEntities = BuildAndAddEntity(style, parent, scope);
      parent?.OrderChildren();
    }

    /// <summary>
    /// Runs an if or for whenever what it reads changes, or once when it reads nothing reactive. The subscriptions belong
    /// to the parent element, so they end when the parent is removed (or rebuilt by an outer if or for)
    /// </summary>
    /// <param name="reactiveProps">The reactive properties the attribute reads</param>
    /// <param name="parent">The element the if or for generates into</param>
    /// <param name="process">The callback that shows the elements</param>
    private static void WatchAndProcess(List<IReactiveProperty?> reactiveProps, UIEntity parent, Action<ReactiveEvent?> process)
    {
      var watched = false;
      foreach (var reactiveProp in reactiveProps)
      {
        if (reactiveProp == null)
          continue;

        // Subscribing reports the current value straight away, which runs the first process
        parent.Disposables.Add(reactiveProp.Subscribe(x => process(x)));
        watched = true;
      }

      if (!watched)
        process(null);
    }

    /// <summary>
    /// The scope of one loop item: the scope around the loop with the item added under the loop's name
    /// </summary>
    private static Dictionary<string, object> ItemScope(Dictionary<string, object>? scope, string name, object? item)
    {
      var itemScope = scope == null ? new Dictionary<string, object>(1) : new Dictionary<string, object>(scope);
      itemScope[name] = item!;
      return itemScope;
    }

    /// <summary>
    /// Changes only the row of a loop that a collection change was about: builds the added item, removes the removed one or
    /// rebuilds the replaced one. Anything else (a whole new list, a change to something else the loop reads, rows that do
    /// not line up with the list) is left to a full rebuild
    /// </summary>
    /// <param name="rows">The elements of each item, in item order</param>
    /// <param name="shown">The elements of all items in item order, kept in step with the rows</param>
    /// <param name="evt">The change, null when the loop runs for the first time</param>
    /// <param name="list">The list the loop is going over now</param>
    /// <param name="style">The style the item elements inherit from</param>
    /// <param name="parent">The element the loop generates into</param>
    /// <param name="scope">The scope around the loop</param>
    /// <param name="name">The name the loop gives each item</param>
    /// <returns>Will return false when the loop needs a full rebuild instead</returns>
    private bool PatchRow(List<List<UIEntity>> rows, List<UIEntity> shown, ReactiveEvent? evt, IEnumerable list, Style style,
      UIEntity parent, Dictionary<string, object>? scope, string name)
    {
      // Only a change to the very list being looped over says which row it is about
      if (evt?.Index is not int index || !ReferenceEquals(evt.Data, list) || list is not IList items)
        return false;

      switch (evt.Type)
      {
        case ReactiveEvent.EventType.Add:
          if (items.Count != rows.Count + 1 || index > rows.Count)
            return false;
          InsertRow(rows, shown, index, BuildRow(rows, index, items[index], style, parent, scope, name));
          return true;
        case ReactiveEvent.EventType.Remove:
          if (items.Count != rows.Count - 1 || index >= rows.Count)
            return false;
          RemoveRow(rows, shown, index);
          return true;
        case ReactiveEvent.EventType.Update:
          if (items.Count != rows.Count || index >= rows.Count)
            return false;
          RemoveRow(rows, shown, index);
          InsertRow(rows, shown, index, BuildRow(rows, index, items[index], style, parent, scope, name));
          return true;
      }
      return false;
    }

    /// <summary>
    /// Where the elements of a row start in the list of all the loop's elements
    /// </summary>
    private static int RowStart(List<List<UIEntity>> rows, int index)
    {
      var start = 0;
      for (var i = 0; i < index; ++i)
        start += rows[i].Count;
      return start;
    }

    /// <summary>
    /// Adds a built row at its index, in the rows and in the list of all the loop's elements
    /// </summary>
    private static void InsertRow(List<List<UIEntity>> rows, List<UIEntity> shown, int index, List<UIEntity> row)
    {
      shown.InsertRange(RowStart(rows, index), row);
      rows.Insert(index, row);
    }

    /// <summary>
    /// Removes the elements of a row, from the rows and from the list of all the loop's elements
    /// </summary>
    private void RemoveRow(List<List<UIEntity>> rows, List<UIEntity> shown, int index)
    {
      var row = rows[index];
      shown.RemoveRange(RowStart(rows, index), row.Count);
      rows.RemoveAt(index);
      foreach (var item in row)
        RemoveElement(item);
    }

    /// <summary>
    /// Builds the elements of one loop item and moves them in front of the item that now follows it, since new elements
    /// are added after all of the parent's children
    /// </summary>
    /// <returns>Will return the elements of the item</returns>
    private List<UIEntity> BuildRow(List<List<UIEntity>> rows, int index, object? item, Style style, UIEntity parent,
      Dictionary<string, object>? scope, string name)
    {
      var row = BuildAndAddEntity(style, parent, ItemScope(scope, name, item));

      // The first element of a later item is where this item's elements go
      UIEntity? next = null;
      for (var i = index; i < rows.Count && next == null; ++i)
        if (rows[i].Count > 0)
          next = rows[i][0];

      if (next != null)
      {
        foreach (var element in row)
          parent.Children.Remove(element);
        parent.Children.InsertRange(parent.Children.IndexOf(next), row);
      }
      return row;
    }

    /// <summary>
    /// Helper method is meant to remove an element and dispose of all relative subscriptions for the entity and
    /// its children
    /// </summary>
    /// <param name="element">The element that should be removed</param>
    protected virtual void RemoveElement(UIEntity element)
    {
      element.Dispose();
    }

    /// <summary>
    /// Helper method meant to attach events to the newly created element
    /// </summary>
    /// <param name="scope">The current scope of variables that exist on the node tree</param>
    /// <param name="element">The UIEntity that events need to be bound too</param>
    /// <param name="events">The list of events that should be attached to this entity</param>
    /// <returns>Will return a list of disposables that were attached to this entity</returns>
    private List<IDisposable> AttachEvents(Dictionary<string, object>? scope, UIEntity element, IEnumerable<EventAttribute> events)
    {
      var result = new List<IDisposable>();
      foreach (var evt in events)
      {
        if (evt != null)
        {
          switch (evt.Name)
          {
            case "Select":
              result.Add(_eventQueue.AddEventListener<SelectEvent>(x => InvokeEvent(element, evt, scope, x), evt.IsGlobal ? null : element.Entity));
              break;
            case "Blur":
              result.Add(_eventQueue.AddEventListener<BlurEvent>(x => InvokeEvent(element, evt, scope, x), evt.IsGlobal ? null : element.Entity));
              break;
            case "Focus":
              result.Add(_eventQueue.AddEventListener<FocusEvent>(x => InvokeEvent(element, evt, scope, x), evt.IsGlobal ? null : element.Entity));
              break;
            case "KeyboardUp":
              result.Add(_eventQueue.AddEventListener<KeyboardUpEvent>(x => InvokeEvent(element, evt, scope, x), evt.IsGlobal ? null : element.Entity));
              break;
            case "MouseDown":
              result.Add(_eventQueue.AddEventListener<MouseDownEvent>(x => InvokeEvent(element, evt, scope, x), evt.IsGlobal ? null : element.Entity));
              break;
            case "MouseMove":
              result.Add(_eventQueue.AddEventListener<MouseMoveEvent>(x => InvokeEvent(element, evt, scope, x), evt.IsGlobal ? null : element.Entity));
              break;
            case "MouseUp":
              result.Add(_eventQueue.AddEventListener<MouseUpEvent>(x => InvokeEvent(element, evt, scope, x), evt.IsGlobal ? null : element.Entity));
              break;
            case "Hover":
              result.Add(_eventQueue.AddEventListener<HoverEvent>(x => InvokeEvent(element, evt, scope, x), evt.IsGlobal ? null : element.Entity));
              break;
            case "MouseEnter":
              result.Add(_eventQueue.AddEventListener<MouseEnterEvent>(x => InvokeEvent(element, evt, scope, x), evt.IsGlobal ? null : element.Entity));
              break;
            case "MouseLeave":
              result.Add(_eventQueue.AddEventListener<MouseLeaveEvent>(x => InvokeEvent(element, evt, scope, x), evt.IsGlobal ? null : element.Entity));
              break;
          }
        }
      }
      return result;
    }

    /// <summary>
    /// Helper method is meant to build and add the entity as well as attach various things to the entity
    /// that was generated
    /// </summary>
    /// <param name="parentStyle">The parent style</param>
    /// <param name="parent">The current parent for this entity</param>
    /// <param name="scope">The current tree scope</param>
    /// <returns>Will return a list of generated entities</returns>
    private List<UIEntity> BuildAndAddEntity(Style parentStyle, UIEntity? parent, Dictionary<string, object>? scope)
    {
      var style = new Style() { Parent = parentStyle };
      var entities = BuildEntity(style, parent, scope) ?? new List<UIEntity>();

      foreach (var entity in entities)
      {
        var styleDisposables = MergeStyles(scope, entity);
        if (styleDisposables != null)
          entity.Disposables.AddRange(styleDisposables);
        entity.Disposables.AddRange(AttachEvents(scope, entity, EventAttributes));
      }

      if (parent?.ScopeKey != null)
        BindRefs(Scope[parent.ScopeKey.Value], entities);

      // The new elements joined the end of their parent's lineage children, which are put in template order once a frame
      if (parent != null)
        Scope.Services.Order.MarkChanged(parent);
      return entities;
    }

    /// <summary>
    /// Helper method is meant to bind references to the current ui component
    /// </summary>
    /// <param name="component">The component to bind entities too</param>
    /// <param name="entities">The list of entities that were created and needs to be bound</param>
    private void BindRefs(UIComponent component, List<UIEntity> entities)
    {
      var refAttr = Known.Ref;
      if (refAttr != null)
      {
        var refField = Scope.ComponentType.GetField(refAttr.Name);
        if (refField != null)
        {
          if (typeof(IEntity).IsAssignableFrom(refField.FieldType))
            refField.SetValue(component, entities.FirstOrDefault()?.Entity);
          else
            refField.SetValue(component, entities.Select(x => x.Entity));
        }

        var refProp = Scope.ComponentType.GetProperty(refAttr.Name);
        if (refProp != null)
        {
          if (typeof(IEntity).IsAssignableFrom(refProp.PropertyType))
            refProp.SetValue(component, entities.FirstOrDefault()?.Entity);
          else
            refProp.SetValue(component, entities.Select(x => x.Entity));
        }
      }
    }

    /// <summary>
    /// Helper method will build the entity and attach its parent and generate the UI for it's children
    /// </summary>
    /// <param name="style">The current style for the entity being created</param>
    /// <param name="parent">The parent that this entity should be attached too</param>
    /// <param name="scope">The tree scope item</param>
    /// <returns>Will return a list of entities that were built</returns>
    private List<UIEntity> BuildEntity(Style style, UIEntity? parent, Dictionary<string, object>? scope)
    {
      var results = AddEntity(style, parent, scope) ?? new List<UIEntity>();
      for (var i = 0; i < results.Count; ++i)
      {
        results[i].Parent = parent;

        foreach (var child in Children)
          child.GenerateUI(style, results[i], scope);
      }
      return results;
    }

    /// <summary>
    /// Helper method is meant to merge some styles to the newly created element
    /// </summary>
    /// <param name="scope">The tree scope</param>
    /// <param name="element">The element that the style should be bound too</param>
    /// <returns>A list of disposables that were generated when the styles were merged</returns>
    /// <exception cref="ArgumentNullException">Will throw a null exception if the component has not be genearted yet</exception>
    private List<IDisposable>? MergeStyles(Dictionary<string, object>? scope, UIEntity element)
    {
      if (element.ScopeKey == null)
        throw new ArgumentNullException("Component");

      var styleAttribute = Known.Style;

      var component = Scope[element.ScopeKey.Value];
      if (styleAttribute != null)
      {
        if (element.Entity == null)
          throw new ArgumentNullException("Entity");

        var sa = element.Entity.GetAddon<StyleAddon>();
        var disposibles = new List<IDisposable>();
        foreach (var item in styleAttribute.Styles)
        {
          // The setter was made when the template was parsed, so no reflection happens here
          switch (item.Type)
          {
            case StyleAttribute.StyleItemType.Basic:
              item.Set(sa.Style, item.GetValue(Scope, element, null, scope));
              break;
            case StyleAttribute.StyleItemType.Hover:
              // Hover styles are only made for elements that use them
              sa.HoverStyle ??= new ChildStyle();
              item.Set(sa.HoverStyle, item.GetValue(Scope, element, null, scope));
              break;
          }

          // Subscribing runs the callback straight away, which reads the addon back from the entity
          element.Entity.Update(sa);

          foreach (var reactive in item.GetReactiveProperties(Scope, element, null, scope))
          {
            if (reactive != null)
              disposibles.Add(reactive.Subscribe(x =>
              {
                var sa = element.Entity.GetAddon<StyleAddon>();
                switch (item.Type)
                {
                  case StyleAttribute.StyleItemType.Basic:
                    item.Set(sa.Style, item.GetValue(Scope, element, null, scope));
                    break;
                  case StyleAttribute.StyleItemType.Hover:
                    sa.HoverStyle ??= new ChildStyle();
                    item.Set(sa.HoverStyle, item.GetValue(Scope, element, null, scope));
                    break;
                }
                element.Entity.Update(sa);

                // Any style can change size or look, layout coalesces requests so this runs at most once a frame
                TriggerUIUpdate(element.Entity);
              }));
          }
        }

        element.Entity.Update(sa);
        return disposibles;
      }
      return null;
    }

    /// <summary>
    /// Helper method is meant to invoke an internal event
    /// </summary>
    /// <typeparam name="T">The type of event that was invoked</typeparam>
    /// <param name="element">The entity that this event was invoked on</param>
    /// <param name="evt">The event attribute this event was invoked with</param>
    /// <param name="scope">The current tree scope</param>
    /// <param name="obj">The event object that invoked this method</param>
    /// <returns>Will return a boolean to determine if the event should stop propegation</returns>
    /// <exception cref="ArgumentNullException">Will throw a null exception if the component has not be genearted yet</exception>
    private bool InvokeEvent<T>(UIEntity element, EventAttribute? evt, Dictionary<string, object>? scope, T obj)
    {
      if (element.ScopeKey == null)
        throw new ArgumentNullException("Component");

      if (evt == null)
        return false;

      if (!string.IsNullOrWhiteSpace(evt.Modifier) && !evt.IsGlobal)
      {
        var mouseObj = obj as MouseEvent;
        if (mouseObj != null && Enum.TryParse<ButtonType>(evt.Modifier, out var buttonType) && mouseObj.Button != buttonType)
          return true;

        /// If we have a modifier we want to make sure that is the only key that will invoke the callback
        /// Example: @KeyboardUp.Enter="OnEnterCallback()"
        var keyboardObj = obj as KeyboardEvent;
        if (keyboardObj != null && Enum.TryParse<Keys>(evt.Modifier, out var keyType) && keyboardObj.Key != keyType)
          return true;
      }
      var result = evt.GetValue(Scope, element, obj, scope);
      if (result == null)
        return true;
      return (bool)result;
    }
  }
}
