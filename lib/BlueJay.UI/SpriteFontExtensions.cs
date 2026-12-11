using BlueJay.Core.Containers;

namespace BlueJay.UI
{
  /// <summary>
  /// Extension methods to help with dealing with sprite fonts
  /// </summary>
  public static class SpriteFontExtensions
  {
    /// <summary>
    /// Will fit a string into a sprite font
    /// </summary>
    /// <remarks>
    /// Uses <see cref="TextWrapper.Wrap"/>, so explicit new lines are kept and words wider than the width are split
    /// </remarks>
    /// <param name="container">The sprite font we need to use to measure the string</param>
    /// <param name="str">The current string we want to fit in the width space</param>
    /// <param name="width">The width space we are fitting the string into</param>
    /// <returns>Will return the fitted string for the space it is in</returns>
    public static string FitString(this ISpriteFontContainer container, string str, int width)
      => TextWrapper.Wrap(str, width, x => container.MeasureString(x).X);
  }
}
