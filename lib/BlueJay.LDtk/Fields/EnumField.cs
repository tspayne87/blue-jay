using System;
using BlueJay.Core.Container;
using Microsoft.Xna.Framework;

namespace BlueJay.LDtk.Fields;

public class EnumField : Field
{
  /// <summary>
  /// The enum value, such as <c>WoodenDoor</c>
  /// </summary>
  public string Enum { get; }

  /// <summary>
  /// The name of the enum the value belongs to, such as <c>Doors</c>
  /// </summary>
  public string? EnumType { get; }
  public ITexture2DContainer? Texture { get; }
  public Rectangle? SourceRectangle { get; }

  public EnumField(string identifier, string enumValue, ITexture2DContainer? texture = null, Rectangle? sourceRectangle = null, string? enumType = null)
    : base(identifier)
  {
    Enum = enumValue ?? throw new ArgumentNullException(nameof(enumValue), "Enum value cannot be null");
    Texture = texture;
    SourceRectangle = sourceRectangle;
    EnumType = enumType;
  }
}
