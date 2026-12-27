using System.Text;

namespace BlueJay.Networking.Internal;

/// <summary>
/// Builds one packet at a time in a buffer that is reused, numbers are little endian
/// </summary>
internal sealed class PacketWriter
{
  /// <summary>
  /// The buffer
  /// </summary>
  private readonly NetworkWriter _writer = new();

  /// <summary>
  /// The packet, only valid until the next <see cref="Start"/>
  /// </summary>
  public ReadOnlySpan<byte> Packet => _writer.Written;

  /// <summary>
  /// Starts a new packet
  /// </summary>
  public PacketWriter Start(PacketKind kind)
  {
    _writer.Clear();
    return Byte((byte)kind);
  }

  /// <summary>
  /// Adds a byte
  /// </summary>
  public PacketWriter Byte(byte value)
  {
    _writer.Write(value);
    return this;
  }

  /// <summary>
  /// Adds a yes or no
  /// </summary>
  public PacketWriter Flag(bool value) => Byte(value ? (byte)1 : (byte)0);

  /// <summary>
  /// Adds an id or a count
  /// </summary>
  public PacketWriter Number(int value)
  {
    _writer.Write(checked((ushort)value));
    return this;
  }

  /// <summary>
  /// Adds text, with its length in front
  /// </summary>
  public PacketWriter Text(string value)
  {
    var bytes = Encoding.UTF8.GetBytes(value);
    return Number(bytes.Length).Bytes(bytes);
  }

  /// <summary>
  /// Adds bytes without a length, they run to the end of the packet
  /// </summary>
  public PacketWriter Bytes(ReadOnlySpan<byte> value)
  {
    _writer.WriteRaw(value);
    return this;
  }
}
