using BlueJay.Component.System.Interfaces;

namespace BlueJay.UI.Factories
{
  /// <summary>
  /// Factory to create animated sprites in the UI
  /// </summary>
  public static class SpriteFactory
  {
    /// <summary>
    /// Creates an animated UI sprite from a sprite sheet
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <param name="assetName">The asset name of the sprite sheet</param>
    /// <param name="frameCount">The number of frames in the animation</param>
    /// <param name="frameTickAmount">How long each frame is shown</param>
    /// <param name="cols">The number of columns in the sprite sheet</param>
    /// <param name="rows">The number of rows in the sprite sheet</param>
    /// <param name="frame">The frame to start on</param>
    /// <param name="style">The styles that will configure where the sprite is</param>
    /// <param name="parent">The current parent this sprite should be bound too</param>
    /// <returns>Will return the configured ui sprite entity</returns>
    [Obsolete("Use AddUITexture with UITextureOptions instead, it supports the same options")]
    public static IEntity AddUISprite(this IServiceProvider provider, string assetName, int frameCount, int frameTickAmount, int cols, int rows = 1, int frame = 0, Style? style = null, IEntity? parent = null)
      => provider.AddUITexture(new UITextureOptions(assetName)
      {
        FrameCount = frameCount,
        FrameTickAmount = frameTickAmount,
        Columns = cols,
        Rows = rows,
        Frame = frame,
      }, style, parent);
  }
}
