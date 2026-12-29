using System.Net;
using BlueJay.Networking.Connectors;
using BlueJay.Networking.LiteNetLib.Internal;

namespace BlueJay.Networking.LiteNetLib;

/// <summary>
/// Direct connections over UDP. An address is "udp:" with an IP address or the name of a computer, and the port if it is not the usual
/// one, such as "udp:192.168.1.5:11715"
/// </summary>
/// <param name="options">The port and timeouts</param>
public sealed class LiteNetLibConnector(LiteNetLibOptions options) : INetworkConnector
{
  /// <inheritdoc />
  public string Name => "udp";

  /// <inheritdoc />
  public bool IsAvailable => true;

  /// <inheritdoc />
  public INetworkLink? Host(HostOptions host, INetworkLinkEvents events)
  {
    var link = new LiteNetLink(options, events);
    link.Host();
    return link;
  }

  /// <inheritdoc />
  public INetworkLink? Join(string address, INetworkLinkEvents events)
  {
    if (!UdpAddress.TryParse(address, options.Port, out var targets))
      return null;
    var link = new LiteNetLink(options, events);
    link.Join(targets);
    return link;
  }
}
