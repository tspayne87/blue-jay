using System;

namespace BlueJay.Core
{
  /// <summary>
  /// Small math helpers that MonoGame does not provide
  /// </summary>
  public static class MathUtils
  {
    /// <summary>
    /// Clamp between two numbers
    /// </summary>
    /// <param name="val">The current value we want to clamp</param>
    /// <param name="min">The minium clamp value</param>
    /// <param name="max">The maxium clamp value</param>
    /// <returns>Will return the clamped number</returns>
    public static float Clamp(float val, float min, float max)
    {
      if (float.IsNaN(val)) throw new ArgumentOutOfRangeException(nameof(val));
      if (float.IsNaN(min)) throw new ArgumentOutOfRangeException(nameof(min));
      if (float.IsNaN(max)) throw new ArgumentOutOfRangeException(nameof(max));
      if (min > max) throw new ArgumentException($"{nameof(min)} cannot be greater than {nameof(max)}");
      return val < min ? min : (val > max ? max : val);
    }

    /// <summary>
    /// Clamp between two numbers
    /// </summary>
    /// <param name="val">The current value we want to clamp</param>
    /// <param name="min">The minium clamp value</param>
    /// <param name="max">The maxium clamp value</param>
    /// <returns>Will return the clamped number</returns>
    public static int Clamp(int val, int min, int max) => val < min ? min : (val > max ? max : val);
  }

  /// <summary>
  /// Old name for <see cref="MathUtils"/>, it clashed with <c>Microsoft.Xna.Framework.MathHelper</c> whenever both
  /// namespaces were imported
  /// </summary>
  [Obsolete("Use BlueJay.Core.MathUtils, MathHelper clashes with Microsoft.Xna.Framework.MathHelper")]
  public static class MathHelper
  {
    /// <inheritdoc cref="MathUtils.Clamp(float, float, float)"/>
    public static float Clamp(float val, float min, float max) => MathUtils.Clamp(val, min, max);

    /// <inheritdoc cref="MathUtils.Clamp(int, int, int)"/>
    public static int Clamp(int val, int min, int max) => MathUtils.Clamp(val, min, max);
  }
}
