using BlueJay.Component.System.Interfaces;
using System.Collections;

namespace BlueJay.Component.System
{
  /// <summary>
  /// The implementation of the layer interface
  /// </summary>
  internal class Layer : ILayer
  {
    /// <summary>
    /// Comparer used to sort entities by weight, cached so sorting does not allocate a delegate
    /// </summary>
    private static readonly Comparer<IEntity> _weightComparer = Comparer<IEntity>.Create((x, y) => x.Weight.CompareTo(y.Weight));

    /// <summary>
    /// The current entities in the layer, only the first <see cref="Count"/> slots are used.
    /// Exposed internally so the query enumerator can walk it without interface calls.
    /// </summary>
    internal IEntity[] Items;

    /// <summary>
    /// The number of entities in the layer
    /// </summary>
    internal int Size;

    /// <inheritdoc />
    public string Id { get; private set; }

    /// <inheritdoc />
    public int Weight { get; private set; }

    /// <inheritdoc />
    public int Count => Size;

    /// <inheritdoc />
    public IEntity this[int index]
    {
      get
      {
        if ((uint)index >= (uint)Size)
          throw new ArgumentOutOfRangeException(nameof(index));
        return Items[index];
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
    public void Remove(IEntity item)
    {
      var index = Array.IndexOf(Items, item, 0, Size);
      if (index < 0)
        return;

      --Size;
      if (index < Size)
        Array.Copy(Items, index + 1, Items, index, Size - index);
      Items[Size] = null!; // Release the reference so it can be collected
    }

    /// <inheritdoc />
    public void Clear()
    {
      Array.Clear(Items, 0, Size);
      Size = 0;
    }

    /// <inheritdoc />
    public IEnumerator<IEntity> GetEnumerator()
    {
      for (var i = 0; i < Size; ++i)
        yield return Items[i];
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc />
    public void UpdateSort() => Array.Sort(Items, 0, Size, _weightComparer);
  }
}
