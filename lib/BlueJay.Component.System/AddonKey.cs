using System.Diagnostics.CodeAnalysis;

namespace BlueJay.Component.System
{
  /// <summary>
  /// Bit mask that represents a set of addons.
  /// </summary>
  /// <remarks>
  /// The first 64 addon bits are stored inline so that the common case never allocates. Any bits past
  /// the first 64 are stored in an immutable overflow array that is shared between keys whenever possible.
  /// The overflow array is always normalized so that it never ends with a zero word and is null when empty.
  /// </remarks>
  public readonly struct AddonKey : IEquatable<AddonKey>
  {
    /// <summary>
    /// The last bit in a word, once reached the next key moves to the next word
    /// </summary>
    private const ulong LastBit = 1UL << 63;

    /// <summary>
    /// The first 64 bits of the key
    /// </summary>
    private readonly ulong _low;

    /// <summary>
    /// Any words past the first 64 bits, null when there are none. Never mutated after construction.
    /// </summary>
    private readonly ulong[]? _high;

    /// <summary>
    /// Privated constructor to only allow entities keys to be created within this class
    /// </summary>
    /// <param name="low">The first 64 bits of the key</param>
    /// <param name="high">The normalized overflow words</param>
    private AddonKey(ulong low, ulong[]? high)
    {
      _low = low;
      _high = high;
    }

    /// <summary>
    /// Overloaded operator to handle the and operator on the addon key
    /// </summary>
    /// <param name="left">The left side of the overloaded operator</param>
    /// <param name="right">The right side of the overloaded operator</param>
    /// <returns>Will return the result of an and operation between the two entities</returns>
    public static AddonKey operator &(AddonKey left, AddonKey right)
    {
      if (left._high == null || right._high == null)
        return new AddonKey(left._low & right._low, null);

      var length = Math.Min(left._high.Length, right._high.Length);
      var high = new ulong[length];
      for (var i = 0; i < length; ++i)
        high[i] = left._high[i] & right._high[i];
      return new AddonKey(left._low & right._low, Normalize(high));
    }

    /// <summary>
    /// Overloaded operator to handle the or operation on the addon key
    /// </summary>
    /// <param name="left">The left side of the overloaded operator</param>
    /// <param name="right">The right side of the overloaded operator</param>
    /// <returns>Will return the result of the or operation on the two addon keys</returns>
    public static AddonKey operator |(AddonKey left, AddonKey right)
    {
      // Overflow arrays are immutable so they can be shared when only one side has them
      if (right._high == null)
        return new AddonKey(left._low | right._low, left._high);
      if (left._high == null)
        return new AddonKey(left._low | right._low, right._high);

      var longer = left._high.Length >= right._high.Length ? left._high : right._high;
      var shorter = ReferenceEquals(longer, left._high) ? right._high : left._high;
      var high = new ulong[longer.Length];
      for (var i = 0; i < longer.Length; ++i)
        high[i] = longer[i] | (i < shorter.Length ? shorter[i] : 0);
      return new AddonKey(left._low | right._low, high);
    }

    /// <summary>
    /// Overloaded operator to handle if the two keys are equal or not
    /// </summary>
    /// <param name="left">The left side of the overloaded operator</param>
    /// <param name="right">The right side of the overloaded operator</param>
    /// <returns>Results in true if the left and right are the same key</returns>
    public static bool operator ==(AddonKey left, AddonKey right)
    {
      if (left._low != right._low) return false;
      if (ReferenceEquals(left._high, right._high)) return true;
      if (left._high == null || right._high == null) return false;
      return left._high.AsSpan().SequenceEqual(right._high);
    }

    /// <summary>
    /// Overloaded operator to handle the not equality between two addon keys
    /// </summary>
    /// <param name="left">The left side of the overloaded operator</param>
    /// <param name="right">The right side of the overloaded operator</param>
    /// <returns>Result of if the two addon keys are not equal</returns>
    public static bool operator !=(AddonKey left, AddonKey right) => !(left == right);

    /// <summary>
    /// Helper method meant to determine if the addon key is none
    /// </summary>
    /// <returns>Helper method to check if the addon keys are none</returns>
    public bool IsNone() => _low == 0 && _high == null;

    /// <summary>
    /// Determines if every bit in the required key is also set in this key, this will not allocate
    /// </summary>
    /// <param name="required">The bits that need to exist in this key</param>
    /// <returns>Will return true if this key contains all of the required bits</returns>
    public bool ContainsAll(in AddonKey required)
    {
      if ((_low & required._low) != required._low)
        return false;

      var requiredHigh = required._high;
      if (requiredHigh == null)
        return true;

      var high = _high;
      if (high == null || high.Length < requiredHigh.Length)
        return false; // Normalized arrays end in a non-zero word, so a shorter array cannot contain it

      for (var i = 0; i < requiredHigh.Length; ++i)
        if ((high[i] & requiredHigh[i]) != requiredHigh[i])
          return false;
      return true;
    }

    /// <summary>
    /// Determines if any bit in the other key is also set in this key, this will not allocate
    /// </summary>
    /// <param name="other">The bits to check against</param>
    /// <returns>Will return true if the two keys share at least one bit</returns>
    public bool ContainsAny(in AddonKey other)
    {
      if ((_low & other._low) != 0)
        return true;

      if (_high == null || other._high == null)
        return false;

      var length = Math.Min(_high.Length, other._high.Length);
      for (var i = 0; i < length; ++i)
        if ((_high[i] & other._high[i]) != 0)
          return true;
      return false;
    }

    /// <inheritdoc />
    public bool Equals(AddonKey other) => this == other;

    /// <inheritdoc />
    public override bool Equals([NotNullWhen(true)] object? obj)
    {
      if (obj is AddonKey e)
        return Equals(e);
      return false;
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
      var result = _low.GetHashCode();
      if (_high != null)
        for (var i = 0; i < _high.Length; ++i)
          result = HashCode.Combine(result, _high[i]);
      return result;
    }

    /// <inheritdoc />
    public override string ToString()
    {
      if (_high == null)
        return $"0x{_low:X}";
      return string.Join(":", _high.Reverse().Select(x => x.ToString("X16"))) + ":" + _low.ToString("X16");
    }

    /// <summary>
    /// Helper internal method meant to increment a key by shifting the bit down the words of the key, this
    /// assumes a single bit key as created by the key helper
    /// </summary>
    /// <returns>Will return a new addon key that has the incremented key</returns>
    internal AddonKey IncrementKey()
    {
      if (_high == null)
      {
        if (_low != LastBit)
          return new AddonKey(_low << 1, null);
        return new AddonKey(0, [1UL]);
      }

      var last = _high[_high.Length - 1];
      var high = new ulong[last == LastBit ? _high.Length + 1 : _high.Length];
      if (last == LastBit)
        high[high.Length - 1] = 1;
      else
        high[high.Length - 1] = last << 1;
      return new AddonKey(0, high);
    }

    /// <summary>
    /// Trims trailing zero words so equality and containment checks can rely on array length
    /// </summary>
    /// <param name="high">The overflow words to normalize</param>
    /// <returns>The normalized overflow words or null if they are all zero</returns>
    private static ulong[]? Normalize(ulong[] high)
    {
      var length = high.Length;
      while (length > 0 && high[length - 1] == 0)
        --length;
      if (length == 0)
        return null;
      if (length != high.Length)
        Array.Resize(ref high, length);
      return high;
    }

    /// <summary>
    /// Implicit cast from the ulong into an adoc key
    /// </summary>
    /// <param name="val">The current value to set as the adhoc key</param>
    public static implicit operator AddonKey(ulong val) => new AddonKey(val, null);

    /// <summary>
    /// Implicit cast from uint into an addoc key
    /// </summary>
    /// <param name="val">The current value to set as the adhoc key</param>
    public static implicit operator AddonKey(uint val) => new AddonKey(val, null);

    /// <summary>
    /// Key that represents one for the key
    /// </summary>
    public static AddonKey One => new AddonKey(1, null);

    /// <summary>
    /// The key that represents none for the addon key
    /// </summary>
    public static AddonKey None => default;
  }
}
