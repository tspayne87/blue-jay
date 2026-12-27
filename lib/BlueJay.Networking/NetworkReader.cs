using System.Buffers.Binary;
using System.Text;
using Microsoft.Xna.Framework;

namespace BlueJay.Networking;

/// <summary>
/// Reads a message, in the order <see cref="NetworkWriter"/> wrote it. Everything throws when there is not enough left, which drops
/// the message, so a message's Read does not have to check for that
/// </summary>
/// <param name="data">What to read</param>
public sealed class NetworkReader(ReadOnlyMemory<byte> data)
{
  /// <summary>
  /// What was not read yet
  /// </summary>
  private ReadOnlyMemory<byte> _rest = data;

  /// <summary>
  /// How many bytes were not read yet. When reading a list, check its count against this before creating it
  /// </summary>
  public int Remaining => _rest.Length;

  /// <summary>
  /// Reads a boolean
  /// </summary>
  public bool ReadBoolean() => Take(1)[0] != 0;

  /// <summary>
  /// Reads a byte
  /// </summary>
  public byte ReadByte() => Take(1)[0];

  /// <summary>
  /// Reads a short
  /// </summary>
  public short ReadInt16() => BinaryPrimitives.ReadInt16LittleEndian(Take(2));

  /// <summary>
  /// Reads an unsigned short
  /// </summary>
  public ushort ReadUInt16() => BinaryPrimitives.ReadUInt16LittleEndian(Take(2));

  /// <summary>
  /// Reads an int
  /// </summary>
  public int ReadInt32() => BinaryPrimitives.ReadInt32LittleEndian(Take(4));

  /// <summary>
  /// Reads a long
  /// </summary>
  public long ReadInt64() => BinaryPrimitives.ReadInt64LittleEndian(Take(8));

  /// <summary>
  /// Reads a float, which can also be infinite or not a number
  /// </summary>
  public float ReadSingle() => BinaryPrimitives.ReadSingleLittleEndian(Take(4));

  /// <summary>
  /// Reads a double, which can also be infinite or not a number
  /// </summary>
  public double ReadDouble() => BinaryPrimitives.ReadDoubleLittleEndian(Take(8));

  /// <summary>
  /// Reads a vector
  /// </summary>
  public Vector2 ReadVector2() => new(ReadSingle(), ReadSingle());

  /// <summary>
  /// Reads a color
  /// </summary>
  public Color ReadColor() => new(ReadByte(), ReadByte(), ReadByte(), ReadByte());

  /// <summary>
  /// Reads text
  /// </summary>
  public string ReadString() => Encoding.UTF8.GetString(Take(ReadInt32()));

  /// <summary>
  /// Reads bytes
  /// </summary>
  public byte[] ReadBytes() => Take(ReadInt32()).ToArray();

  /// <summary>
  /// Takes bytes from the front. Nothing is set aside for them before it is known that they are there
  /// </summary>
  private ReadOnlySpan<byte> Take(int size)
  {
    if (size < 0 || size > _rest.Length)
      throw new InvalidDataException($"Reading {size} bytes, but {_rest.Length} are left");
    var taken = _rest.Span[..size];
    _rest = _rest[size..];
    return taken;
  }
}
