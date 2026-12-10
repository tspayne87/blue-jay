using BlueJay.Core;
using BlueJay.Core.Containers;

namespace BlueJay.Component.System.Interfaces
{
  /// <summary>
  /// The fonts registered for the game, looked up by name
  /// </summary>
  public interface IFontCollection
  {
    /// <summary>
    /// The global list of sprite fonts
    /// </summary>
    Dictionary<string, ISpriteFontContainer> SpriteFonts { get; }

    /// <summary>
    /// The global list of texture fonts
    /// </summary>
    Dictionary<string, TextureFont> TextureFonts { get; }
  }
}
