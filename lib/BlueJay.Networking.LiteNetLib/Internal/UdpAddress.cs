using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace BlueJay.Networking.LiteNetLib.Internal;

/// <summary>
/// Reads and writes addresses. One can hold several places separated by commas, all leading to the same computer
/// </summary>
internal static class UdpAddress
{
  /// <summary>
  /// The most places in one address
  /// </summary>
  public const int MaxPlaces = 8;

  /// <summary>
  /// Reads an address
  /// </summary>
  /// <param name="text">The text to read</param>
  /// <param name="defaultPort">The port when there is none</param>
  /// <param name="places">Where it leads, an <see cref="IPEndPoint"/> or a <see cref="DnsEndPoint"/> that still has to be looked up</param>
  /// <returns>Will return false if any part of it makes no sense</returns>
  public static bool TryParse(string text, int defaultPort, out List<EndPoint> places)
  {
    places = new();
    foreach (var part in text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
    {
      if (places.Count == MaxPlaces || Parse(part, defaultPort) is not { } place)
        return false;
      places.Add(place);
    }
    return places.Count > 0;
  }

  /// <summary>
  /// Reads the places in an address that are IP addresses, leaving out what makes no sense. For text from other computers
  /// </summary>
  public static List<IPEndPoint> ParseIPs(string text)
    => text.Split(',').Take(MaxPlaces).Select(x => Parse(x, 0)).OfType<IPEndPoint>().Distinct().ToList();

  /// <summary>
  /// This computer's addresses on its networks, the one others can most likely reach first
  /// </summary>
  public static List<UnicastIPAddressInformation> Local()
  {
    try
    {
      // Only a real network has a way out of it, not the ones made for virtual machines
      return NetworkInterface.GetAllNetworkInterfaces()
        .Where(x => x.OperationalStatus == OperationalStatus.Up && x.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .Select(x => x.GetIPProperties())
        .OrderByDescending(x => x.GatewayAddresses.Any(y => y.Address.AddressFamily == AddressFamily.InterNetwork && !y.Address.Equals(IPAddress.Any)))
        .SelectMany(x => x.UnicastAddresses)
        .Where(x => x.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(x.Address)
          && x.Address.GetAddressBytes() is not [169, 254, ..])
        .ToList();
    }
    catch (NetworkInformationException)
    {
      return new();
    }
  }

  /// <summary>
  /// Reads one place
  /// </summary>
  private static EndPoint? Parse(string text, int defaultPort)
  {
    // A number alone would be read as an IP address
    if (IPEndPoint.TryParse(text, out var ip) && (text.Contains('.') || text.Contains(':')))
    {
      if (ip.Port == 0)
        ip.Port = defaultPort;
      return ip.Port == 0 || ip.Address.Equals(IPAddress.Any) || ip.Address.Equals(IPAddress.IPv6Any) || ip.Address.Equals(IPAddress.Broadcast)
        ? null : ip;
    }

    var split = text.LastIndexOf(':');
    var name = split < 0 ? text : text[..split];
    var port = defaultPort;
    if (split >= 0 && !int.TryParse(text[(split + 1)..], out port))
      return null;
    return port is > 0 and <= IPEndPoint.MaxPort && Uri.CheckHostName(name) == UriHostNameType.Dns && !name.All(char.IsDigit)
      ? new DnsEndPoint(name, port) : null;
  }
}
