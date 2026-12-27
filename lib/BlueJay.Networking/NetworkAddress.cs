using System.Diagnostics.CodeAnalysis;

namespace BlueJay.Networking;

/// <summary>
/// Where to find a session. As text it is the connector's name, a colon and the connector's own address, such as
/// "udp:192.168.1.5:7777"
/// </summary>
/// <param name="Connector">The name of the connector it is for</param>
/// <param name="Value">The address, only the connector knows what it means</param>
public readonly record struct NetworkAddress(string Connector, string Value)
{
  /// <summary>
  /// Reads an address from text. This does not check if the connector understands it
  /// </summary>
  /// <param name="text">The text to read</param>
  /// <param name="address">The address</param>
  /// <returns>Will return false if the text has no connector or nothing after it</returns>
  public static bool TryParse([NotNullWhen(true)] string? text, out NetworkAddress address)
  {
    address = default;
    var trimmed = text?.Trim() ?? string.Empty;
    var split = trimmed.IndexOf(':');
    if (split <= 0 || split == trimmed.Length - 1)
      return false;

    address = new NetworkAddress(trimmed[..split], trimmed[(split + 1)..]);
    return true;
  }

  /// <inheritdoc />
  public override string ToString() => $"{Connector}:{Value}";
}
