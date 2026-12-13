using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Events.Interfaces;
using BlueJay.UI.Addons;
using BlueJay.UI.Component.Events;
using BlueJay.UI.Events;
using BlueJay.Utils;

namespace BlueJay.UI.Component.Nodes
{
  /// <summary>
  /// Keeps each element's lineage children (the order layout places them in) in the order of the template. New elements
  /// join the end of their parent's lineage children, so an element added by an if or a for, or into a slot, can land
  /// after siblings that come later in the template. Elements whose children changed are remembered and put in order once
  /// a frame, each one only walking its own children
  /// </summary>
  internal class NodeOrderService
  {
    /// <summary>
    /// The event queue the once a frame <see cref="UpdateNodeOrder"/> goes through
    /// </summary>
    private readonly IEventQueue _events;

    /// <summary>
    /// The screen, used to size the layout request after a reorder
    /// </summary>
    private readonly IScreenViewport _screen;

    /// <summary>
    /// The elements (each one owning an entity) whose children changed since the last flush
    /// </summary>
    private readonly HashSet<UIEntity> _dirty = new HashSet<UIEntity>();

    /// <summary>
    /// Scratch list of the entities an element's children should be, in template order. Reused between flushes
    /// </summary>
    private readonly List<IEntity> _ordered = new List<IEntity>();

    /// <summary>
    /// Scratch list of the elements being flushed, so marking during a flush is safe
    /// </summary>
    private readonly List<UIEntity> _flushing = new List<UIEntity>();

    /// <summary>
    /// Constructor to build out the service
    /// </summary>
    /// <param name="events">The event queue the once a frame order update goes through</param>
    /// <param name="screen">The screen, used to size the layout request after a reorder</param>
    public NodeOrderService(IEventQueue events, IScreenViewport screen)
    {
      _events = events;
      _screen = screen;
    }

    /// <summary>
    /// Remembers that an element's children changed, its lineage children are put in order with the next flush
    /// </summary>
    /// <param name="element">The element that got new children</param>
    public void MarkChanged(UIEntity element)
    {
      // Elements without an entity (component roots, slots) put their children under the nearest element that has one
      var owner = element;
      while (owner != null && owner.OwnEntity == null)
        owner = owner.Parent;

      if (owner != null && _dirty.Add(owner))
        _events.DispatchEventOnce(new UpdateNodeOrder());
    }

    /// <summary>
    /// Puts the lineage children of every element marked since the last flush in template order
    /// </summary>
    public void Flush()
    {
      _flushing.AddRange(_dirty);
      _dirty.Clear();
      foreach (var element in _flushing)
        Order(element);
      _flushing.Clear();
    }

    /// <summary>
    /// Puts one element's lineage children in the order of its children in the element tree
    /// </summary>
    private void Order(UIEntity element)
    {
      var entity = element.OwnEntity;
      if (element.IsDisposed || entity == null || !entity.TryGetAddon<LineageAddon>(out var la))
        return;

      _ordered.Clear();
      Collect(element, _ordered);

      var children = la.Children;
      if (SameOrder(children, _ordered))
      {
        _ordered.Clear();
        return;
      }

      if (children.Count == _ordered.Count && AllChildrenOf(entity, _ordered))
      {
        children.Clear();
        children.AddRange(_ordered);
      }
      else
      {
        // Lineage children the element tree does not know about keep their order after the ones it does
        var rank = new Dictionary<IEntity, int>(_ordered.Count);
        for (var i = 0; i < _ordered.Count; ++i)
          rank[_ordered[i]] = i;
        var keyed = children.Select((x, i) => (Rank: rank.TryGetValue(x, out var r) ? r : int.MaxValue, Index: i, Entity: x)).ToList();
        keyed.Sort((x, y) => x.Rank != y.Rank ? x.Rank.CompareTo(y.Rank) : x.Index.CompareTo(y.Index));
        children.Clear();
        children.AddRange(keyed.Select(x => x.Entity));
      }
      _ordered.Clear();

      entity.Update(la);
      _events.DispatchEvent(new UIUpdateEvent() { Size = new Size(_screen.Width, _screen.Height), Element = entity });
    }

    /// <summary>
    /// Adds the entities an element's children own, going through children without an entity (component roots, slots)
    /// </summary>
    private static void Collect(UIEntity element, List<IEntity> entities)
    {
      foreach (var child in element.Children)
      {
        if (child.OwnEntity != null)
          entities.Add(child.OwnEntity);
        else
          Collect(child, entities);
      }
    }

    /// <summary>
    /// If two lists hold the same entities in the same order
    /// </summary>
    private static bool SameOrder(List<IEntity> current, List<IEntity> ordered)
    {
      if (current.Count != ordered.Count)
        return false;
      for (var i = 0; i < current.Count; ++i)
        if (current[i] != ordered[i])
          return false;
      return true;
    }

    /// <summary>
    /// If every entity is a lineage child of the parent, so with equal counts the two lists hold the same entities
    /// </summary>
    private static bool AllChildrenOf(IEntity parent, List<IEntity> entities)
    {
      foreach (var entity in entities)
        if (!entity.TryGetAddon<LineageAddon>(out var la) || la.Parent != parent)
          return false;
      return true;
    }
  }
}
