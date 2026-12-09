using BlueJay.Component.System.Interfaces;
using System.Collections.Concurrent;
using System.Numerics;

namespace BlueJay.Component.System
{
  /// <summary>
  /// Internal class is meant to create bit identifiers without having to lock up bits if the items are not used
  /// </summary>
  public static class KeyHelper
  {
    /// <summary>
    /// Creates an identifier based on the generics
    /// </summary>
    /// <typeparam name="T1">The first addon</typeparam>
    /// <returns>Will return a generated key based on the addon generics</returns>
    public static AddonKey Create<T1>() where T1 : IAddon => Get<T1>();

    /// <summary>
    /// Creates an identifier based on the generics
    /// </summary>
    /// <typeparam name="T1">The first addon</typeparam>
    /// <typeparam name="T2">The second addon</typeparam>
    /// <returns>Will return a generated key based on the addon generics</returns>
    public static AddonKey Create<T1, T2>() where T1 : IAddon where T2 : IAddon => Get<T1>() | Get<T2>();

    /// <summary>
    /// Creates an identifier based on the generics
    /// </summary>
    /// <typeparam name="T1">The first addon</typeparam>
    /// <typeparam name="T2">The second addon</typeparam>
    /// <typeparam name="T3">The third addon</typeparam>
    /// <returns>Will return a generated key based on the addon generics</returns>
    public static AddonKey Create<T1, T2, T3>() where T1 : IAddon where T2 : IAddon where T3 : IAddon => Get<T1>() | Get<T2>() | Get<T3>();

    /// <summary>
    /// Creates an identifier based on the generics
    /// </summary>
    /// <typeparam name="T1">The first addon</typeparam>
    /// <typeparam name="T2">The second addon</typeparam>
    /// <typeparam name="T3">The third addon</typeparam>
    /// <typeparam name="T4">The forth addon</typeparam>
    /// <returns>Will return a generated key based on the addon generics</returns>
    public static AddonKey Create<T1, T2, T3, T4>() where T1 : IAddon where T2 : IAddon where T3 : IAddon where T4 : IAddon => Get<T1>() | Get<T2>() | Get<T3>() | Get<T4>();

    /// <summary>
    /// Creates an identifier based on the generics
    /// </summary>
    /// <typeparam name="T1">The first addon</typeparam>
    /// <typeparam name="T2">The second addon</typeparam>
    /// <typeparam name="T3">The third addon</typeparam>
    /// <typeparam name="T4">The forth addon</typeparam>
    /// <typeparam name="T5">The fifth addon</typeparam>
    /// <returns>Will return a generated key based on the addon generics</returns>
    public static AddonKey Create<T1, T2, T3, T4, T5>() where T1 : IAddon where T2 : IAddon where T3 : IAddon where T4 : IAddon where T5 : IAddon => Get<T1>() | Get<T2>() | Get<T3>() | Get<T4>() | Get<T5>();

    /// <summary>
    /// Creates an identifier based on the generics
    /// </summary>
    /// <typeparam name="T1">The first addon</typeparam>
    /// <typeparam name="T2">The second addon</typeparam>
    /// <typeparam name="T3">The third addon</typeparam>
    /// <typeparam name="T4">The forth addon</typeparam>
    /// <typeparam name="T5">The fifth addon</typeparam>
    /// <typeparam name="T6">The sixth addon</typeparam>
    /// <returns>Will return a generated key based on the addon generics</returns>
    public static AddonKey Create<T1, T2, T3, T4, T5, T6>() where T1 : IAddon where T2 : IAddon where T3 : IAddon where T4 : IAddon where T5 : IAddon where T6 : IAddon => Get<T1>() | Get<T2>() | Get<T3>() | Get<T4>() | Get<T5>() | Get<T6>();

    /// <summary>
    /// Creates an identifier based on the generics
    /// </summary>
    /// <typeparam name="T1">The first addon</typeparam>
    /// <typeparam name="T2">The second addon</typeparam>
    /// <typeparam name="T3">The third addon</typeparam>
    /// <typeparam name="T4">The forth addon</typeparam>
    /// <typeparam name="T5">The fifth addon</typeparam>
    /// <typeparam name="T6">The sixth addon</typeparam>
    /// <typeparam name="T7">The seventh addon</typeparam>
    /// <returns>Will return a generated key based on the addon generics</returns>
    public static AddonKey Create<T1, T2, T3, T4, T5, T6, T7>() where T1 : IAddon where T2 : IAddon where T3 : IAddon where T4 : IAddon where T5 : IAddon where T6 : IAddon where T7 : IAddon => Get<T1>() | Get<T2>() | Get<T3>() | Get<T4>() | Get<T5>() | Get<T6>() | Get<T7>();

    /// <summary>
    /// Creates an identifier based on the generics
    /// </summary>
    /// <typeparam name="T1">The first addon</typeparam>
    /// <typeparam name="T2">The second addon</typeparam>
    /// <typeparam name="T3">The third addon</typeparam>
    /// <typeparam name="T4">The forth addon</typeparam>
    /// <typeparam name="T5">The fifth addon</typeparam>
    /// <typeparam name="T6">The sixth addon</typeparam>
    /// <typeparam name="T7">The seventh addon</typeparam>
    /// <typeparam name="T8">The eighth addon</typeparam>
    /// <returns>Will return a generated key based on the addon generics</returns>
    public static AddonKey Create<T1, T2, T3, T4, T5, T6, T7, T8>() where T1 : IAddon where T2 : IAddon where T3 : IAddon where T4 : IAddon where T5 : IAddon where T6 : IAddon where T7 : IAddon where T8 : IAddon => Get<T1>() | Get<T2>() | Get<T3>() | Get<T4>() | Get<T5>() | Get<T6>() | Get<T7>() | Get<T8>();

    /// <summary>
    /// Creates an identifier based on the generics
    /// </summary>
    /// <typeparam name="T1">The first addon</typeparam>
    /// <typeparam name="T2">The second addon</typeparam>
    /// <typeparam name="T3">The third addon</typeparam>
    /// <typeparam name="T4">The forth addon</typeparam>
    /// <typeparam name="T5">The fifth addon</typeparam>
    /// <typeparam name="T6">The sixth addon</typeparam>
    /// <typeparam name="T7">The seventh addon</typeparam>
    /// <typeparam name="T8">The eighth addon</typeparam>
    /// <typeparam name="T9">the nineth addon</typeparam>
    /// <returns>Will return a generated key based on the addon generics</returns>
    public static AddonKey Create<T1, T2, T3, T4, T5, T6, T7, T8, T9>() where T1 : IAddon where T2 : IAddon where T3 : IAddon where T4 : IAddon where T5 : IAddon where T6 : IAddon where T7 : IAddon where T8 : IAddon where T9 : IAddon => Get<T1>() | Get<T2>() | Get<T3>() | Get<T4>() | Get<T5>() | Get<T6>() | Get<T7>() | Get<T8>() | Get<T9>();

    /// <summary>
    /// Creates an identifier based on the generics
    /// </summary>
    /// <typeparam name="T1">The first addon</typeparam>
    /// <typeparam name="T2">The second addon</typeparam>
    /// <typeparam name="T3">The third addon</typeparam>
    /// <typeparam name="T4">The forth addon</typeparam>
    /// <typeparam name="T5">The fifth addon</typeparam>
    /// <typeparam name="T6">The sixth addon</typeparam>
    /// <typeparam name="T7">The seventh addon</typeparam>
    /// <typeparam name="T8">The eighth addon</typeparam>
    /// <typeparam name="T9">the nineth addon</typeparam>
    /// <typeparam name="T10">The tenth addon</typeparam>
    /// <returns>Will return a generated key based on the addon generics</returns>
    public static AddonKey Create<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>() where T1 : IAddon where T2 : IAddon where T3 : IAddon where T4 : IAddon where T5 : IAddon where T6 : IAddon where T7 : IAddon where T8 : IAddon where T9 : IAddon where T10 : IAddon => Get<T1>() | Get<T2>() | Get<T3>() | Get<T4>() | Get<T5>() | Get<T6>() | Get<T7>() | Get<T8>() | Get<T9>() | Get<T10>();

    /// <summary>
    /// Creates an identifier based on the types given, only counts IAddon items
    /// </summary>
    /// <param name="types">The addons we need to process</param>
    /// <returns>Will return a bit mask identifier for finding entities</returns>
    public static AddonKey Create(params Type[] types)
    {
      AddonKey id = AddonKey.None;
      for (var i = 0; i < types.Length; ++i)
        if (typeof(IAddon).IsAssignableFrom(types[i]))
          id |= GetIdentifier(types[i]);
      return id;
    }


    /// <summary>
    /// Lock used when a new identifier needs to be generated
    /// </summary>
    private static readonly object _lock = new object();

    /// <summary>
    /// The current next key we should make for an addon
    /// </summary>
    private static AddonKey _nextKey = AddonKey.One;

    /// <summary>
    /// The generation of the cache, incremented whenever the cache is reset so per type caches are rebuilt
    /// </summary>
    private static int _generation;

    /// <summary>
    /// The cache of keys based on the type of object given
    /// </summary>
    private static readonly ConcurrentDictionary<Type, AddonKey> _cache = new ConcurrentDictionary<Type, AddonKey>();

    /// <summary>
    /// Per type cache so that generic lookups do not need to hit the dictionary or allocate
    /// </summary>
    /// <typeparam name="T">The addon type being cached</typeparam>
    private static class KeyCache<T>
    {
      public static AddonKey Key;
      public static int Generation = -1;
    }

    /// <summary>
    /// Gets the cached identifier for a specific addon type
    /// </summary>
    /// <typeparam name="T">The addon type</typeparam>
    /// <returns>Will return the identifier for the addon type</returns>
    private static AddonKey Get<T>() where T : IAddon
    {
      var generation = Volatile.Read(ref _generation);
      if (KeyCache<T>.Generation != generation)
      {
        KeyCache<T>.Key = GetIdentifier(typeof(T));
        Volatile.Write(ref KeyCache<T>.Generation, generation);
      }
      return KeyCache<T>.Key;
    }

    /// <summary>
    /// Helper method is meant to create an identifier if one does not exist and return either the cached or the created one
    /// </summary>
    /// <param name="key">The object we are working with when building out the identifier</param>
    /// <returns>Will return the identifier for the specific obj/type</returns>
    private static AddonKey GetIdentifier(Type key)
    {
      if (_cache.TryGetValue(key, out var result))
        return result;

      lock (_lock)
      {
        if (!_cache.TryGetValue(key, out result))
        {
          result = _nextKey;
          _nextKey = _nextKey.IncrementKey();
          _cache[key] = result;
        }
        return result;
      }
    }

    /// <summary>
    /// Internal method meant to be used by unit tests to set key values so that edge cases can be tests
    /// </summary>
    /// <param name="key">The current key to be set as</param>
    internal static void SetNext(AddonKey key)
    {
      lock (_lock)
      {
        _nextKey = key;
        _cache.Clear();
        Interlocked.Increment(ref _generation);
      }
    }
  }
}
