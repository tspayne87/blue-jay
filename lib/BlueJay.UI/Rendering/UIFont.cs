using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Core.Containers;
using Microsoft.Xna.Framework;

namespace BlueJay.UI.Rendering
{
  /// <summary>
  /// The font a UI element resolved from its styles, either a sprite font or a texture font with a size
  /// </summary>
  internal readonly struct UIFont
  {
    /// <summary>
    /// The sprite font to use, null when a texture font is used
    /// </summary>
    public ISpriteFontContainer? SpriteFont { get; }

    /// <summary>
    /// The texture font to use, null when a sprite font is used
    /// </summary>
    public TextureFont? TextureFont { get; }

    /// <summary>
    /// The size the texture font should be drawn at
    /// </summary>
    public int Size { get; }

    /// <summary>
    /// Constructor to build out a sprite font
    /// </summary>
    /// <param name="spriteFont">The sprite font to use</param>
    public UIFont(ISpriteFontContainer spriteFont)
    {
      SpriteFont = spriteFont;
      TextureFont = null;
      Size = 1;
    }

    /// <summary>
    /// Constructor to build out a texture font
    /// </summary>
    /// <param name="textureFont">The texture font to use</param>
    /// <param name="size">The size the texture font should be drawn at</param>
    public UIFont(TextureFont textureFont, int size)
    {
      SpriteFont = null;
      TextureFont = textureFont;
      Size = Math.Max(size, 1);
    }

    /// <summary>
    /// Measures the string with this font
    /// </summary>
    /// <param name="str">The string to measure</param>
    /// <returns>Will return the size of the string</returns>
    public Vector2 Measure(string str)
    {
      if (SpriteFont != null) return SpriteFont.MeasureString(str);
      if (TextureFont != null) return TextureFont.MeasureString(str, Size);
      return Vector2.Zero;
    }

    /// <summary>
    /// Resolves the font for an entity from its (inherited) styles, the sprite font wins when both are set
    /// </summary>
    /// <param name="entity">The entity to resolve the font for</param>
    /// <param name="fonts">The font collection the names are looked up in</param>
    /// <param name="font">The font that was found</param>
    /// <returns>Will return false when no font was set on the entity or its ancestors</returns>
    /// <exception cref="InvalidOperationException">Thrown when the style names a font that was never loaded</exception>
    public static bool TryResolve(IEntity entity, IFontCollection fonts, out UIFont font)
      => TryResolve(entity.GetStyle(x => x.Font), entity.GetStyle(x => x.TextureFont), entity.GetStyle(x => x.TextureFontSize), fonts, out font);

    /// <summary>
    /// Resolves a font from style values that were already inherited, a sprite font wins over a texture font
    /// </summary>
    /// <param name="spriteName">The sprite font name, if any</param>
    /// <param name="textureName">The texture font name, if any</param>
    /// <param name="textureSize">The texture font size, 1 when not set</param>
    /// <param name="fonts">The font collection to find the fonts in</param>
    /// <param name="font">The resolved font</param>
    /// <returns>Will return true if a font name was set</returns>
    /// <exception cref="InvalidOperationException">When a font name was set but the font was never added</exception>
    public static bool TryResolve(string? spriteName, string? textureName, int? textureSize, IFontCollection fonts, out UIFont font)
    {
      if (spriteName != null)
      {
        if (!fonts.SpriteFonts.TryGetValue(spriteName, out var spriteFont))
          throw new InvalidOperationException($"The sprite font '{spriteName}' was used in a UI style but was never added to the font collection");
        font = new UIFont(spriteFont);
        return true;
      }

      if (textureName != null)
      {
        if (!fonts.TextureFonts.TryGetValue(textureName, out var textureFont))
          throw new InvalidOperationException($"The texture font '{textureName}' was used in a UI style but was never added to the font collection");
        font = new UIFont(textureFont, textureSize ?? 1);
        return true;
      }

      font = default;
      return false;
    }
  }
}
