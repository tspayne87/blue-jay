using System.Buffers.Binary;
using System.Text;

namespace BlueJay.Networking.Internal;

/// <summary>
/// Reads a packet from another computer. Reading past the end gives empty values and sets <see cref="IsBroken"/>, it never throws
/// </summary>
/// <param name="data">The packet</param>
internal ref struct PacketReader(ReadOnlySpan<byte> data)
{
  /// <summary>
  /// What was not read yet
  /// </summary>
  public ReadOnlySpan<byte> Rest { get; private set; } = data;

  /// <summary>
  /// If more was read than there was
  /// </summary>
  public bool IsBroken { get; private set; }

  /// <summary>
  /// If everything was read and it was all there
  /// </summary>
  public readonly bool IsComplete => !IsBroken && Rest.IsEmpty;

  /// <summary>
  /// Reads a byte
  /// </summary>
  public byte Byte()
  {
    var bytes = Take(1);
    return bytes.IsEmpty ? (byte)0 : bytes[0];
  }

  /// <summary>
  /// Reads a player id or a count
  /// </summary>
  public int Number()
  {
    var bytes = Take(2);
    return bytes.IsEmpty ? 0 : BinaryPrimitives.ReadUInt16LittleEndian(bytes);
  }

  /// <summary>
  /// Reads text
  /// </summary>
  public string Text() => Encoding.UTF8.GetString(Take(Number()));

  /// <summary>
  /// Reads bytes that have no length in front
  /// </summary>
  public ReadOnlySpan<byte> Bytes(int size) => Take(size);

  /// <summary>
  /// Reads a reason, one that this version does not know becomes <see cref="SessionReason.Error"/>
  /// </summary>
  public SessionReason Reason()
  {
    var reason = (SessionReason)Byte();
    return Enum.IsDefined(reason) ? reason : SessionReason.Error;
  }

  /// <summary>
  /// Takes bytes from the front, or none if there are not enough
  /// </summary>
  private ReadOnlySpan<byte> Take(int size)
  {
    if (IsBroken || Rest.Length < size)
    {
      IsBroken = true;
      return default;
    }
    var taken = Rest[..size];
    Rest = Rest[size..];
    return taken;
  }
}
