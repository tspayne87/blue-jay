using Microsoft.Xna.Framework;

namespace BlueJay.LDtk.Data;

/// <summary>
/// A value of an IntGrid layer as LDtk defines it
/// </summary>
/// <param name="Value">The number stored in the grid</param>
/// <param name="Identifier">The name of the value, if it has one</param>
/// <param name="Color">The color LDtk shows it in</param>
/// <param name="Group">The name of the group it is in, if any</param>
public sealed record LDtkIntGridValue(int Value, string? Identifier, Color Color, string? Group);
