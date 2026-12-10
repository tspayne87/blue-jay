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

      public AddonSlot(T value) => Value = value;

      public override IAddon Copy() => Value;
    }

    /// <summary>
    /// The event queue
    /// </summary>
    private readonly IEventQueue _eventQueue;

    /// <summary>
    /// The list of addons that are bound to this entity
    /// </summary>
    private AddonSlot[] _addons;

    /// <summary>
    /// The list of addon keys meant to be a quick lookup for the addons
    /// </summary>
    private AddonKey[] _addonKeys;

    /// <summary>
    /// The id based on the addons in this entity
    /// </summary>
    private AddonKey _addonsId;

    /// <inheritdoc />
    public long Id { get; set; }

    /// <inheritdoc />
    public bool Active { get; set; }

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
      Active = true;
      Layer = string.Empty;
    }

    #region Lifecycle Methods
    /// <inheritdoc />
    public bool Add<T>(T addon)
      where T : struct, IAddon
    {
      var key = KeyHelper.Create<T>();
      if (!_addonsId.ContainsAny(key))
      {
        Array.Resize(ref _addons, _addons.Length + 1);
        Array.Resize(ref _addonKeys, _addonKeys.Length + 1);
        _addons[_addons.Length - 1] = new AddonSlot<T>(addon);
        _addonKeys[_addons.Length - 1] = key;
        _addonsId |= key;

        _eventQueue.DispatchEvent(new AddAddonEvent(addon), this);
        return true;
      }
      return false;
    }

    /// <inheritdoc />
    public bool Remove<T>(T addon)
      where T : struct, IAddon => Remove<T>();

    /// <inheritdoc />
    public bool Remove<T>()
      where T : struct, IAddon
    {
      var index = IndexOf<T>();
      if (index != -1)
      {
        var addon = _addons[index].Copy();
        for (var i = index + 1; i < _addons.Length; ++i)
        {
          _addons[i - 1] = _addons[i];
          _addonKeys[i - 1] = _addonKeys[i];
        }
        Array.Resize(ref _addons, _addons.Length - 1);
        Array.Resize(ref _addonKeys, _addonKeys.Length - 1);

        _addonsId = AddonKey.None;
        for (var i = 0; i < _addonKeys.Length; ++i)
          _addonsId |= _addonKeys[i];

        _eventQueue.DispatchEvent(new RemoveAddonEvent(addon), this);
        return true;
      }
      return false;
    }

    /// <inheritdoc />
    public bool Update<T>(T addon)
      where T : struct, IAddon
    {
      var index = IndexOf<T>();
      if (index != -1)
      {
        // Copy the value into the slot, the caller's struct stays independent from the stored one
        ((AddonSlot<T>)_addons[index]).Value = addon;
        _eventQueue.DispatchEvent(new UpdateAddonEvent(addon), this);
        return true;
      }
      return false;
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
      for (var i = 0; i < _addons.Length; ++i)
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
      return ((AddonSlot<T>)_addons[index]).Value;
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
      addon = ((AddonSlot<T>)_addons[index]).Value;
      return true;
    }

    /// <summary>
    /// Finds the slot for an addon type, the type check on the slot does not allocate
    /// </summary>
    /// <typeparam name="T">The addon type we are looking for</typeparam>
    /// <returns>The index of the addon or -1 if it does not exist</returns>
    private int IndexOf<T>()
      where T : struct, IAddon
    {
      var addons = _addons;
      for (var i = 0; i < addons.Length; ++i)
        if (addons[i] is AddonSlot<T>)
          return i;
      return -1;
    }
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
