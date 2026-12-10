using BlueJay.Component.System.Interfaces;
using System.Collections;

namespace BlueJay.Component.System
{
  /// <summary>
  /// The implementation of the layer interface
  /// </summary>
  /// <remarks>
  /// Entities removed while the layer is being walked are left as empty (null) slots so that anything walking
  /// the layer does not skip the entity that would otherwise shift into the removed slot. The empty slots are
  /// compacted once the last walker leaves the layer.
  /// </remarks>
  internal class Layer : ILayer
  {
    /// <summary>
    /// Comparer used to sort entities by weight, cached so sorting does not allocate a delegate. Empty slots sort last.
    /// </summary>
    private static readonly Comparer<IEntity?> _weightComparer = Comparer<IEntity?>.Create((x, y) =>
    {
      if (x == null) return y == null ? 0 : 1;
      if (y == null) return -1;
      return x.Weight.CompareTo(y.Weight);
    });

    /// <summary>
    /// The current entities in the layer, only the first <see cref="Size"/> slots are used and slots can be null
    /// while the layer is being walked. Exposed internally so the query enumerator can walk it without interface calls.
    /// </summary>
    internal IEntity?[] Items;

    /// <summary>
    /// The number of used slots in the layer, including empty slots left by removals during a walk
    /// </summary>
    internal int Size;

    /// <summary>
    /// The number of empty slots waiting to be compacted
    /// </summary>
    private int _holes;

    /// <summary>
    /// The number of enumerators currently walking this layer
    /// </summary>
    private int _walkers;

    /// <inheritdoc />
    public string Id { get; private set; }

    /// <inheritdoc />
    public int Weight { get; private set; }

    /// <inheritdoc />
    public int Count => Size - _holes;

    /// <inheritdoc />
    public IEntity this[int index]
    {
      get
      {
        if ((uint)index >= (uint)Count)
          throw new ArgumentOutOfRangeException(nameof(index));

        if (_holes == 0)
          return Items[index]!;

        // Slow path while there are empty slots, skip them to find the logical index
        for (var i = 0; i < Size; ++i)
        {
          var item = Items[i];
          if (item != null && index-- == 0)
            return item;
        }
        throw new ArgumentOutOfRangeException(nameof(index));
      }
    }

    /// <summary>
    /// Constructor to build out the layer
    /// </summary>
    /// <param name="id">The id for the layer</param>
    /// <param name="weight">The current weight of the layer</param>
    public Layer(string id, int weight)
    {
      Id = id;
      Weight = weight;
      Items = [];
    }

    /// <inheritdoc />
    public void Add(IEntity item)
    {
      if (Size == Items.Length)
        Array.Resize(ref Items, Items.Length == 0 ? 4 : Items.Length * 2);
      Items[Size++] = item;
    }

    /// <inheritdoc />
    public void Remove(IEntity item) => TryRemove(item);

    /// <summary>
    /// Removes an entity from the layer
    /// </summary>
    /// <param name="item">The entity to remove</param>
    /// <returns>Will return true if the entity was in the layer</returns>
    internal bool TryRemove(IEntity item)
    {
      var index = Array.IndexOf(Items, item, 0, Size);
      if (index < 0)
        return false;

      if (_walkers > 0)
      {
        // Something is walking the layer, leave an empty slot so its position stays valid
        Items[index] = null;
        ++_holes;
        return true;
      }

      --Size;
      if (index < Size)
        Array.Copy(Items, index + 1, Items, index, Size - index);
      Items[Size] = null; // Release the reference so it can be collected
      return true;
    }

    /// <inheritdoc />
    public void Clear()
    {
      Array.Clear(Items, 0, Size);
      Size = 0;
      _holes = 0;
    }

    /// <inheritdoc />
    public IEnumerator<IEntity> GetEnumerator()
    {
      BeginWalk();
      try
      {
        for (var i = 0; i < Size; ++i)
        {
          var item = Items[i];
          if (item != null)
            yield return item;
        }
      }
      finally
      {
        EndWalk();
      }
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc />
    public void UpdateSort()
    {
      if (_walkers == 0)
        Compact();
      Array.Sort(Items, 0, Size, _weightComparer);
    }

    /// <summary>
    /// Marks that an enumerator has started walking this layer, removals become empty slots until it ends
    /// </summary>
    internal void BeginWalk() => ++_walkers;

    /// <summary>
    /// Marks that an enumerator has stopped walking this layer, compacting empty slots once nothing is walking it
    /// </summary>
    internal void EndWalk()
    {
      if (_walkers > 0 && --_walkers == 0)
        Compact();
    }

    /// <summary>
    /// Removes the empty slots left by removals during a walk, keeping the order of the remaining entities
    /// </summary>
    private void Compact()
    {
      if (_holes == 0)
        return;

      var write = 0;
      for (var read = 0; read < Size; ++read)
      {
        var item = Items[read];
        if (item != null)
          Items[write++] = item;
      }
      Array.Clear(Items, write, Size - write);
      Size = write;
      _holes = 0;
    }
  }
}
