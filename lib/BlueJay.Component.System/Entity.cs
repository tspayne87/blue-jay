using BlueJay.Component.System.Interfaces;
using BlueJay.Component.System.Events;
using BlueJay.Events.Interfaces;

namespace BlueJay.Component.System
{
  /// <summary>
  /// The basic building block for the component system that determines the objects in the game
  /// </summary>
  /// <remarks>
  /// Addons are passed by value, every getter returns a copy and the stored value only changes through
  /// <see cref="Update{T}(T)"/> / <see cref="Upsert{T}(T)"/>. The storage slots are never handed out of the entity.
  /// </remarks>
  public class Entity : IEntity
  {
    /// <summary>
    /// Storage slot for a single addon, kept private so no caller can hold a reference to the stored value
    /// </summary>
    private abstract class AddonSlot
    {
      /// <summary>
      /// The addon type's index from <see cref="AddonTypeIndex{T}"/>, used to keep the slot lookup in step
      /// </summary>
      public readonly int TypeIndex;

      protected AddonSlot(int typeIndex) => TypeIndex = typeIndex;

      /// <summary>
      /// Boxes a copy of the stored value, used when an <see cref="IAddon"/> has to leave the entity
      /// </summary>
      public abstract IAddon Copy();
    }

    /// <summary>
    /// Typed storage slot so reads and updates do not need to box
    /// </summary>
    /// <typeparam name="T">The addon type</typeparam>
    private sealed class AddonSlot<T> : AddonSlot
      where T : struct, IAddon
    {
      public T Value;

      public AddonSlot(T value) : base(AddonTypeIndex<T>.Value) => Value = value;

      public override IAddon Copy() => Value;
    }

    /// <summary>
    /// Counter that hands out a permanent small index to each addon type
    /// </summary>
    private static int _nextTypeIndex = -1;

    /// <summary>
    /// A permanent index per addon type used to find its slot without scanning, unlike addon keys this is never reset
    /// </summary>
    /// <typeparam name="T">The addon type</typeparam>
    private static class AddonTypeIndex<T>
      where T : struct, IAddon
    {
      public static readonly int Value = Interlocked.Increment(ref _nextTypeIndex);
    }

    /// <summary>
    /// The event queue
    /// </summary>
    private readonly IEventQueue _eventQueue;

    /// <summary>
    /// The addons that are bound to this entity, only the first <see cref="_count"/> slots are used
    /// </summary>
    private AddonSlot[] _addons;

    /// <summary>
    /// The addon keys for each slot, meant to be a quick lookup for the addons
    /// </summary>
    private AddonKey[] _addonKeys;

    /// <summary>
    /// The number of addons on this entity
    /// </summary>
    private int _count;

    /// <summary>
    /// Maps an addon type index to its slot plus one, zero means the entity does not have that addon
    /// </summary>
    private byte[] _slotByType;

    /// <summary>
    /// The id based on the addons in this entity
    /// </summary>
    private AddonKey _addonsId;

    /// <inheritdoc />
    public long Id { get; set; }

    /// <summary>
    /// If the entity is active
    /// </summary>
    private bool _active;

    /// <inheritdoc />
    /// <remarks>
    /// Changing it raises an <see cref="ActiveChangeEvent"/> right away when something listens for it, so listeners
    /// can react before the next system runs
    /// </remarks>
    public bool Active
    {
      get => _active;
      set
      {
        if (_active == value)
          return;

        _active = value;
        if (_eventQueue.HasListeners<ActiveChangeEvent>())
          _eventQueue.DispatchEventNow(new ActiveChangeEvent(value), this);
      }
    }

    /// <inheritdoc />
    public string Layer { get; internal set; }

    /// <inheritdoc />
    public int Weight { get; set; }

    /// <summary>
    /// Constructor to build out this entity through DI
    /// </summary>
    /// <param name="eventQueue">The event queue</param>
    public Entity(IEventQueue eventQueue)
    {
      _eventQueue = eventQueue;

      _addonsId = AddonKey.None;
      _addons = [];
      _addonKeys = [];
      _slotByType = [];
      _active = true;
      Layer = string.Empty;
    }

    #region Lifecycle Methods
    /// <inheritdoc />
    /// <remarks>Addon events are only created when something listens for them, so they cost nothing otherwise.</remarks>
    public bool Add<T>(T addon)
      where T : struct, IAddon
    {
      var key = KeyHelper.Create<T>();
      if (_addonsId.ContainsAny(key))
        return false;

      if (_count == _addons.Length)
      {
        var capacity = _addons.Length == 0 ? 4 : _addons.Length * 2;
        Array.Resize(ref _addons, capacity);
        Array.Resize(ref _addonKeys, capacity);
      }
      if (_count == byte.MaxValue)
        throw new InvalidOperationException($"An entity can not have more than {byte.MaxValue - 1} addons");

      var typeIndex = AddonTypeIndex<T>.Value;
      if (typeIndex >= _slotByType.Length)
        Array.Resize(ref _slotByType, Math.Max(typeIndex + 1, _slotByType.Length * 2));

      _addons[_count] = new AddonSlot<T>(addon);
      _addonKeys[_count] = key;
      _slotByType[typeIndex] = (byte)(_count + 1);
      ++_count;
      _addonsId |= key;

      if (_eventQueue.HasListeners<AddAddonEvent>())
        _eventQueue.DispatchEvent(new AddAddonEvent(addon), this);
      return true;
    }

    /// <inheritdoc />
    public bool Remove<T>(T addon)
      where T : struct, IAddon => Remove<T>();

    /// <inheritdoc />
    public bool Remove<T>()
      where T : struct, IAddon
    {
      var index = IndexOf<T>();
      if (index == -1)
        return false;

      var removed = _addons[index];
      _slotByType[removed.TypeIndex] = 0;

      --_count;
      for (var i = index; i < _count; ++i)
      {
        _addons[i] = _addons[i + 1];
        _addonKeys[i] = _addonKeys[i + 1];
        _slotByType[_addons[i].TypeIndex] = (byte)(i + 1);
      }
      _addons[_count] = null!; // Release the slot so it can be collected
      _addonKeys[_count] = AddonKey.None;

      _addonsId = AddonKey.None;
      for (var i = 0; i < _count; ++i)
        _addonsId |= _addonKeys[i];

      if (_eventQueue.HasListeners<RemoveAddonEvent>())
        _eventQueue.DispatchEvent(new RemoveAddonEvent(removed.Copy()), this);
      return true;
    }

    /// <inheritdoc />
    /// <remarks>Addon events are only created when something listens for them, so they cost nothing otherwise.</remarks>
    public bool Update<T>(T addon)
      where T : struct, IAddon
    {
      var index = IndexOf<T>();
      if (index == -1)
        return false;

      // Copy the value into the slot, the caller's struct stays independent from the stored one
      SlotAt<T>(index).Value = addon;
      if (_eventQueue.HasListeners<UpdateAddonEvent>())
        _eventQueue.DispatchEvent(new UpdateAddonEvent(addon), this);
      return true;
    }

    /// <inheritdoc />
    public bool Upsert<T>(T addon)
      where T : struct, IAddon
    {
      if (Update(addon))
        return false;
      return Add(addon);
    }
    #endregion

    #region Getter Methods
    /// <inheritdoc />
    public bool MatchKey(AddonKey key) => _addonsId.ContainsAll(key);

    /// <inheritdoc />
    public IEnumerable<IAddon> GetAddons(AddonKey key)
    {
      for (var i = 0; i < _count; ++i)
      {
        if (key.ContainsAll(_addonKeys[i]))
        {
          yield return _addons[i].Copy();
        }
      }
    }

    /// <inheritdoc />
    public T GetAddon<T>()
      where T : struct, IAddon
    {
      var index = IndexOf<T>();
      if (index == -1)
      {
        WarnMissingInDebug<T>();
        return default;
      }
      return SlotAt<T>(index).Value;
    }

    /// <summary>
    /// Where Debug builds write the missing addon warning, internal so tests can capture it
    /// </summary>
    internal static Action<string> MissingAddonWarning = message => global::System.Diagnostics.Debug.WriteLine(message);

    /// <summary>
    /// The addon types this entity has already warned about, so a missing addon read every frame warns only once
    /// </summary>
    private HashSet<Type>? _warnedMissing;

    /// <summary>
    /// In Debug builds of the framework a missing addon is usually a bug, so write a warning to the debug output.
    /// Release builds compile this call away and keep silently returning <c>default(T)</c>.
    /// </summary>
    /// <typeparam name="T">The addon type that was missing</typeparam>
    [global::System.Diagnostics.Conditional("DEBUG")]
    private void WarnMissingInDebug<T>()
      where T : struct, IAddon
    {
      _warnedMissing ??= new HashSet<Type>();
      if (_warnedMissing.Add(typeof(T)))
        MissingAddonWarning($"BlueJay: entity {Id} does not have a {typeof(T).Name}, GetAddon returned default. Use TryGetAddon<{typeof(T).Name}> when the addon may be missing.");
    }

    /// <inheritdoc />
    public bool TryGetAddon<T>(out T addon)
      where T : struct, IAddon
    {
      var index = IndexOf<T>();
      if (index == -1)
      {
        addon = default;
        return false;
      }
      addon = SlotAt<T>(index).Value;
      return true;
    }

    /// <summary>
    /// Finds the slot for an addon type without scanning the addons
    /// </summary>
    /// <typeparam name="T">The addon type we are looking for</typeparam>
    /// <returns>The index of the addon or -1 if it does not exist</returns>
    private int IndexOf<T>()
      where T : struct, IAddon
    {
      var typeIndex = AddonTypeIndex<T>.Value;
      var slots = _slotByType;
      return (uint)typeIndex < (uint)slots.Length ? slots[typeIndex] - 1 : -1;
    }

    /// <summary>
    /// Gets the typed slot at an index found by <see cref="IndexOf{T}"/>, the lookup guarantees the slot type so the
    /// cast check is skipped
    /// </summary>
    /// <typeparam name="T">The addon type</typeparam>
    /// <param name="index">The slot index</param>
    /// <returns>The typed slot</returns>
    private AddonSlot<T> SlotAt<T>(int index)
      where T : struct, IAddon
      => global::System.Runtime.CompilerServices.Unsafe.As<AddonSlot<T>>(_addons[index]);
    #endregion

    /// <inheritdoc />
    public virtual void Dispose()
    {

    }

    /// <inheritdoc />
    public bool Contains<A1>() where A1 : struct, IAddon
      => MatchKey(KeyHelper.Create<A1>());

    /// <inheritdoc />
    public bool Contains<A1, A2>() where A1 : struct, IAddon where A2 : struct, IAddon
      => MatchKey(KeyHelper.Create<A1, A2>());

    /// <inheritdoc />
    public bool Contains<A1, A2, A3>() where A1 : struct, IAddon where A2 : struct, IAddon where A3 : struct, IAddon
      => MatchKey(KeyHelper.Create<A1, A2, A3>());

    /// <inheritdoc />
    public bool Contains<A1, A2, A3, A4>() where A1 : struct, IAddon where A2 : struct, IAddon where A3 : struct, IAddon where A4 : struct, IAddon
      => MatchKey(KeyHelper.Create<A1, A2, A3, A4>());

    /// <inheritdoc />
    public bool Contains<A1, A2, A3, A4, A5>() where A1 : struct, IAddon where A2 : struct, IAddon where A3 : struct, IAddon where A4 : struct, IAddon where A5 : struct, IAddon
      => MatchKey(KeyHelper.Create<A1, A2, A3, A4, A5>());

    /// <inheritdoc />
    public bool Contains<A1, A2, A3, A4, A5, A6>() where A1 : struct, IAddon where A2 : struct, IAddon where A3 : struct, IAddon where A4 : struct, IAddon where A5 : struct, IAddon where A6 : struct, IAddon
      => MatchKey(KeyHelper.Create<A1, A2, A3, A4, A5, A6>());

    /// <inheritdoc />
    public bool Contains<A1, A2, A3, A4, A5, A6, A7>() where A1 : struct, IAddon where A2 : struct, IAddon where A3 : struct, IAddon where A4 : struct, IAddon where A5 : struct, IAddon where A6 : struct, IAddon where A7 : struct, IAddon
      => MatchKey(KeyHelper.Create<A1, A2, A3, A4, A5, A6, A7>());

    /// <inheritdoc />
    public bool Contains<A1, A2, A3, A4, A5, A6, A7, A8>() where A1 : struct, IAddon where A2 : struct, IAddon where A3 : struct, IAddon where A4 : struct, IAddon where A5 : struct, IAddon where A6 : struct, IAddon where A7 : struct, IAddon where A8 : struct, IAddon
      => MatchKey(KeyHelper.Create<A1, A2, A3, A4, A5, A6, A7, A8>());

    /// <inheritdoc />
    public bool Contains<A1, A2, A3, A4, A5, A6, A7, A8, A9>() where A1 : struct, IAddon where A2 : struct, IAddon where A3 : struct, IAddon where A4 : struct, IAddon where A5 : struct, IAddon where A6 : struct, IAddon where A7 : struct, IAddon where A8 : struct, IAddon where A9 : struct, IAddon
      => MatchKey(KeyHelper.Create<A1, A2, A3, A4, A5, A6, A7, A8, A9>());

    /// <inheritdoc />
    public bool Contains<A1, A2, A3, A4, A5, A6, A7, A8, A9, A10>() where A1 : struct, IAddon where A2 : struct, IAddon where A3 : struct, IAddon where A4 : struct, IAddon where A5 : struct, IAddon where A6 : struct, IAddon where A7 : struct, IAddon where A8 : struct, IAddon where A9 : struct, IAddon where A10 : struct, IAddon
      => MatchKey(KeyHelper.Create<A1, A2, A3, A4, A5, A6, A7, A8, A9, A10>());
  }
}
