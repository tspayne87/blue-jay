using System.Buffers.Binary;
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
  /// If an address only works on some network of its own, such as at home or in a VPN, and not on the internet
  /// </summary>
  public static bool IsPrivate(IPAddress address)
    => Plain(address) is { AddressFamily: AddressFamily.InterNetwork } ip
      ? ip.GetAddressBytes() is [10, ..] or [172, >= 16 and < 32, ..] or [192, 168, ..] or [100, >= 64 and < 128, ..]
      : address.IsIPv6UniqueLocal || address.IsIPv6LinkLocal;

  /// <summary>
  /// Picks the places from another computer that the next host can really be at. The host chooses them, or the player who is next, and they
  /// could name computers that have nothing to do with the game, to have everyone send them something
  /// </summary>
  /// <param name="places">The places</param>
  /// <param name="host">Where the host is that sent them</param>
  public static List<IPEndPoint> Reachable(List<IPEndPoint> places, IPAddress host)
    => Reachable(places, host, Local().Select(x => (x.Address, x.PrefixLength)).ToArray());

  /// <inheritdoc cref="Reachable(List{IPEndPoint}, IPAddress)" />
  /// <param name="places">The places</param>
  /// <param name="host">Where the host is that sent them</param>
  /// <param name="local">This computer's own IPv4 addresses, and how many bits of each are the network</param>
  internal static List<IPEndPoint> Reachable(List<IPEndPoint> places, IPAddress host, params (IPAddress Address, int Prefix)[] local)
  {
    var isHostHere = IPAddress.IsLoopback(host) || local.Any(x => x.Address.Equals(Plain(host)));
    var isHostNear = isHostHere || IsPrivate(host);
    var hasPublic = false;
    return places.Where(place =>
    {
      // Games get a high port when they join. The low ones belong to services such as DNS
      var address = Plain(place.Address);
      if (place.Port < 1024 || address.IsIPv6Multicast || address.AddressFamily == AddressFamily.InterNetwork && address.GetAddressBytes()[0] >= 224)
        return false;
      if (IPAddress.IsLoopback(address))
        return isHostHere; // The next host is on the old one's computer, so this only means the right one there
      var networks = local.Where(x => IsInNetwork(address, x.Address, x.Prefix)).ToArray();
      if (networks.Any(x => IsBroadcast(address, x.Prefix)))
        return false;
      if (IsPrivate(address))
        return isHostNear || networks.Length > 0;

      // The one the host sees. Nobody has more than that
      var isFirst = !hasPublic;
      hasPublic = true;
      return isFirst;
    }).ToList();
  }

  /// <summary>
  /// An IPv4 address that is written as IPv6 as what it is
  /// </summary>
  private static IPAddress Plain(IPAddress address) => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

  /// <summary>
  /// If an address is on one of this computer's networks
  /// </summary>
  private static bool IsInNetwork(IPAddress address, IPAddress local, int prefix)
    => address.AddressFamily == AddressFamily.InterNetwork && ((Number(address) ^ Number(local)) & ~HostBits(prefix)) == 0;

  /// <summary>
  /// If an address means every computer on a network
  /// </summary>
  private static bool IsBroadcast(IPAddress address, int prefix)
    => prefix < 31 && (Number(address) & HostBits(prefix)) == HostBits(prefix);

  /// <summary>
  /// The bits of an address that are not the network
  /// </summary>
  private static uint HostBits(int prefix) => prefix > 31 ? 0 : uint.MaxValue >> prefix;

  /// <summary>
  /// The bits of an IPv4 address
  /// </summary>
  private static uint Number(IPAddress address) => BinaryPrimitives.ReadUInt32BigEndian(address.GetAddressBytes());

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
