using Microsoft.Xna.Framework;

namespace BlueJay.Networking.Test;

/// <summary>
/// A message anyone can send
/// </summary>
public record Number(int Value) : INetworkMessage<Number>
{
  public void Write(NetworkWriter writer) => writer.Write(Value);
  public static Number Read(NetworkReader reader) => new(reader.ReadInt32());
}

/// <summary>
/// A message only the host can send
/// </summary>
public record Decision(int Value) : INetworkMessage<Decision>
{
  public void Write(NetworkWriter writer) => writer.Write(Value);
  public static Decision Read(NetworkReader reader) => new(reader.ReadInt32());
}

/// <summary>
/// An unreliable message
/// </summary>
public record Position(byte[] Bytes) : INetworkMessage<Position>
{
  public void Write(NetworkWriter writer) => writer.Write(Bytes);
  public static Position Read(NetworkReader reader) => new(reader.ReadBytes());
}

/// <summary>
/// A message without anything in it, as a struct
/// </summary>
public readonly record struct Nothing : INetworkMessage<Nothing>
{
  public void Write(NetworkWriter writer) { }
  public static Nothing Read(NetworkReader reader) => new();
}

/// <summary>
/// A message with one of everything
/// </summary>
public record Everything(bool A, byte B, short C, ushort D, int E, long F, float G, double H, string I, string J, Vector2 K, Color L)
  : INetworkMessage<Everything>
{
  public void Write(NetworkWriter writer)
  {
    writer.Write(A);
    writer.Write(B);
    writer.Write(C);
    writer.Write(D);
    writer.Write(E);
    writer.Write(F);
    writer.Write(G);
    writer.Write(H);
    writer.Write(I);
    writer.Write(J);
    writer.Write(K);
    writer.Write(L);
  }

  public static Everything Read(NetworkReader reader) => new(reader.ReadBoolean(), reader.ReadByte(), reader.ReadInt16(),
    reader.ReadUInt16(), reader.ReadInt32(), reader.ReadInt64(), reader.ReadSingle(), reader.ReadDouble(), reader.ReadString(),
    reader.ReadString(), reader.ReadVector2(), reader.ReadColor());
}

/// <summary>
/// A message nobody registered
/// </summary>
public record Forgotten : INetworkMessage<Forgotten>
{
  public void Write(NetworkWriter writer) => throw new NotSupportedException();
  public static Forgotten Read(NetworkReader reader) => new();
}
