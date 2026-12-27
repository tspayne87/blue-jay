using System.Buffers.Binary;
using System.Text;
using Microsoft.Xna.Framework;

namespace BlueJay.Networking;

/// <summary>
/// Writes a message. Add extension methods for the game's own types, and matching ones to <see cref="NetworkReader"/>
/// </summary>
public sealed class NetworkWriter
{
  /// <summary>
  /// The buffer, grows when needed
  /// </summary>
  private byte[] _buffer = new byte[256];

  /// <summary>
  /// How many bytes were written
  /// </summary>
  public int Length { get; private set; }

  /// <summary>
  /// What was written, only valid until more is written
  /// </summary>
  public ReadOnlySpan<byte> Written => _buffer.AsSpan(0, Length);

  /// <summary>
  /// Writes a boolean, as one byte
  /// </summary>
  public void Write(bool value) => Take(1)[0] = value ? (byte)1 : (byte)0;

  /// <summary>
  /// Writes a byte
  /// </summary>
  public void Write(byte value) => Take(1)[0] = value;

  /// <summary>
  /// Writes a short
  /// </summary>
  public void Write(short value) => BinaryPrimitives.WriteInt16LittleEndian(Take(2), value);

  /// <summary>
  /// Writes an unsigned short
  /// </summary>
  public void Write(ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(Take(2), value);

  /// <summary>
  /// Writes an int
  /// </summary>
  public void Write(int value) => BinaryPrimitives.WriteInt32LittleEndian(Take(4), value);

  /// <summary>
  /// Writes a long
  /// </summary>
  public void Write(long value) => BinaryPrimitives.WriteInt64LittleEndian(Take(8), value);

  /// <summary>
  /// Writes a float
  /// </summary>
  public void Write(float value) => BinaryPrimitives.WriteSingleLittleEndian(Take(4), value);

  /// <summary>
  /// Writes a double
  /// </summary>
  public void Write(double value) => BinaryPrimitives.WriteDoubleLittleEndian(Take(8), value);

  /// <summary>
  /// Writes a vector
  /// </summary>
  public void Write(Vector2 value)
  {
    Write(value.X);
    Write(value.Y);
  }

  /// <summary>
  /// Writes a color, as four bytes
  /// </summary>
  public void Write(Color value)
  {
    Write(value.R);
    Write(value.G);
    Write(value.B);
    Write(value.A);
  }

  /// <summary>
  /// Writes text, which cannot be null
  /// </summary>
  public void Write(string value)
  {
    ArgumentNullException.ThrowIfNull(value);
    var size = Encoding.UTF8.GetByteCount(value);
    Write(size);
    Encoding.UTF8.GetBytes(value, Take(size));
  }

  /// <summary>
  /// Writes bytes and how many there are
  /// </summary>
  public void Write(ReadOnlySpan<byte> value)
  {
    Write(value.Length);
    WriteRaw(value);
  }

  /// <summary>
  /// Writes bytes without their length
  /// </summary>
  internal void WriteRaw(ReadOnlySpan<byte> value) => value.CopyTo(Take(value.Length));

  /// <summary>
  /// Starts over, keeping the buffer
  /// </summary>
  internal void Clear() => Length = 0;

  /// <summary>
  /// Makes room at the end
  /// </summary>
  private Span<byte> Take(int size)
  {
    if (_buffer.Length < Length + size)
      Array.Resize(ref _buffer, Math.Max(_buffer.Length * 2, Length + size));
    Length += size;
    return _buffer.AsSpan(Length - size, size);
  }
}
