namespace BlueJay.Common
{
  /// <summary>
  /// Helpers for walking enum values without boxing
  /// </summary>
  internal static class EnumHelper
  {
    /// <summary>
    /// Gets each distinct value of an enum once, meant to be cached by the caller
    /// </summary>
    /// <typeparam name="T">The enum type</typeparam>
    /// <returns>Will return the distinct enum values</returns>
    internal static T[] Values<T>()
      where T : struct, Enum
      => Enum.GetValues<T>().Distinct().ToArray();
  }
}
