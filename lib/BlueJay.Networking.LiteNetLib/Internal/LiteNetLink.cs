using System.Net;
using System.Net.Sockets;
using BlueJay.Networking.Connectors;
using LiteNetLib;
using LiteNetLib.Utils;

namespace BlueJay.Networking.LiteNetLib.Internal;

/// <summary>
/// The connections of one session, over one UDP port
/// </summary>
/// <remarks>
/// LiteNetLib calls the listener methods from two threads of its own, sometimes while it holds its own locks. So never call into it
/// while holding <see cref="_lock"/>, or the two can wait for each other forever.
/// </remarks>
internal sealed class LiteNetLink : INetworkLink, INetEventListener
{
  /// <summary>
  /// The first thing in a request to connect, so that other programs that use LiteNetLib are ignored
  /// </summary>
  private const string Key = "BlueJay";

  /// <summary>
  /// The size of our packets. The default has no room for the largest unreliable message, and this still fits every normal network
  /// </summary>
  private const int PacketSize = 1164;

  /// <summary>
  /// The bytes of a part of a large message that are not the message
  /// </summary>
  private const int PartHeaderSize = 10;

  /// <summary>
  /// The most connections, a few more than players as some are only there to be told no
  /// </summary>
  private const int MaxConnections = NetworkLimits.MaxPlayers + 32;

  /// <summary>
  /// The port and timeouts
  /// </summary>
  private readonly LiteNetLibOptions _options;

  /// <summary>
  /// What to report to
  /// </summary>
  private readonly INetworkLinkEvents _events;

  /// <summary>
  /// The socket and its connections
  /// </summary>
  private readonly NetManager _net;

  /// <summary>
  /// Guards everything below, and keeps the reports in order
  /// </summary>
  private readonly object _lock = new();

  /// <summary>
  /// The open connections by their number
  /// </summary>
  private readonly Dictionary<int, Connection> _connections = new();

  /// <summary>
  /// The number of the last connection
  /// </summary>
  private int _lastId;

  /// <summary>
  /// If this is a host, so others can connect
  /// </summary>
  private bool _isHost;

  /// <summary>
  /// If nothing may be reported anymore
  /// </summary>
  private bool _isSilent;

  /// <summary>
  /// How many tries to join are left, 0 when not joining
  /// </summary>
  private int _attempts;

  /// <summary>
  /// Where the next host is, null when not moving
  /// </summary>
  private List<IPEndPoint>? _movingTo;

  /// <summary>
  /// If a try to reach the next host failed, so it is time for another
  /// </summary>
  private bool _tryAgain;

  /// <summary>
  /// Client only: where the last host is
  /// </summary>
  private IPAddress _host = IPAddress.None;

  /// <summary>
  /// Creates the link, which does nothing until it hosts or joins
  /// </summary>
  /// <param name="options">The port and timeouts</param>
  /// <param name="events">What to report to</param>
  public LiteNetLink(LiteNetLibOptions options, INetworkLinkEvents events)
  {
    _options = options;
    _events = events;
    _net = new NetManager(this, options.Layer?.Invoke())
    {
      UnsyncedEvents = true, // The inbox can wait for the game, and has a limit
      AutoRecycle = true,
      ReceivePollingTime = 5000, // Microseconds. Closing waits for this on the game thread, and the default would take a few frames
      MtuOverride = PacketSize,
      MaxFragmentsCount = (NetworkLimits.MaxReliableSize + NetworkLimits.HeaderSize) / (PacketSize - PartHeaderSize) + 1,
      DisconnectTimeout = (int)options.DisconnectTimeout.TotalMilliseconds,
      PingInterval = (int)options.PingInterval.TotalMilliseconds,
      ReconnectDelay = (int)options.RetryDelay.TotalMilliseconds,
      MaxConnectAttempts = options.MaxAttempts
    };
  }

  /// <summary>
  /// The other sides of the open connections, for tests
  /// </summary>
  internal IPEndPoint[] Remotes
  {
    get
    {
      lock (_lock)
        return _connections.Values.Select(x => new IPEndPoint(x.Peer.Address, x.Peer.Port)).ToArray();
    }
  }

  /// <summary>
  /// The socket and its connections, for tests
  /// </summary>
  internal NetManager Net => _net;

  /// <summary>
  /// Starts accepting connections
  /// </summary>
  public void Host()
  {
    if (_net.Start(_options.Port) || _net.Start(0))
      Accept();
    else
      Fail(SessionReason.Unavailable);
  }

  /// <summary>
  /// Starts connecting to a host, at all its places at once
  /// </summary>
  public void Join(List<EndPoint> places)
  {
    if (!_net.Start(0))
    {
      Fail(SessionReason.Unavailable);
      return;
    }

    _attempts = places.Count;
    foreach (var name in places.OfType<DnsEndPoint>())
      _ = LookUpAsync(name);
    Connect(places.OfType<IPEndPoint>());
  }

  /// <inheritdoc />
  public void Update()
  {
    List<IPEndPoint>? places;
    lock (_lock)
    {
      places = _tryAgain && _connections.Count == 0 ? _movingTo : null;
      _tryAgain = false;
    }
    if (places != null)
      Connect(places);
  }

  /// <inheritdoc />
  public bool Send(int connection, ReadOnlySpan<byte> data, Delivery delivery)
  {
    if (Find(connection) is not { } peer || peer.ConnectionState != ConnectionState.Connected)
      return false;

    if (delivery == Delivery.Unreliable)
    {
      if (data.Length > peer.GetMaxSinglePacketSize(DeliveryMethod.Unreliable))
        return false;
      peer.Send(data, DeliveryMethod.Unreliable);
      return true;
    }

    // It has no limit of its own. Checked before adding, so a message of any size fits when there is room
    if (peer.GetPacketsCountInReliableQueue(true) >= _options.MaxQueuedPackets)
      return false;
    peer.Send(data, DeliveryMethod.ReliableOrdered);
    return true;
  }

  /// <inheritdoc />
  public void Disconnect(int connection, SessionReason reason)
  {
    Connection? found;
    lock (_lock)
      _connections.Remove(connection, out found);
    found?.Peer.Disconnect([(byte)reason]);
  }

  /// <inheritdoc />
  public void SetJoinable(bool joinable)
  {
    // Nobody is shown these sessions
  }

  /// <inheritdoc />
  public int? GetPing(int connection)
  {
    lock (_lock)
      return _connections.TryGetValue(connection, out var found) ? found.Ping : null;
  }

  /// <inheritdoc />
  public string? GetAddress(int connection)
  {
    lock (_lock)
    {
      if (!_connections.TryGetValue(connection, out var found))
        return null;

      // As seen from here, which is all there is for someone behind a router, and as they see it themselves. On the same network or
      // computer only one of the two may work for the others
      var seen = new IPEndPoint(found.Peer.Address, found.Peer.Port);
      return string.Join(',', UdpAddress.ParseIPs(found.Places ?? string.Empty).Where(x => UdpAddress.IsPrivate(x.Address)).Prepend(seen).Distinct().Take(UdpAddress.MaxPlaces));
    }
  }

  /// <inheritdoc />
  public string GetSource(int connection)
  {
    if (Find(connection) is not { } peer)
      return string.Empty;

    // With IPv6 everyone has many addresses, and the first half is what their network has in common
    var bytes = peer.Address.GetAddressBytes();
    return Convert.ToHexString(bytes, 0, bytes.Length == 16 && !peer.Address.IsIPv4MappedToIPv6 ? 8 : bytes.Length);
  }

  /// <inheritdoc />
  public void HandOver(int connection)
  {
    // There is nothing but the connections
  }

  /// <inheritdoc />
  public string MoveTo(string address)
  {
    List<IPEndPoint> places;
    lock (_lock)
      _movingTo = places = UdpAddress.Reachable(UdpAddress.ParseIPs(address), _host);
    Connect(places);
    return address;
  }

  /// <inheritdoc />
  public void TakeOver(HostOptions options) => Accept();

  /// <inheritdoc />
  public void Dispose()
  {
    lock (_lock)
    {
      _isSilent = true;
      _connections.Clear();
    }
    _net.Stop(true); // Tells the others
  }

  /// <summary>
  /// Lets others connect from now on
  /// </summary>
  private void Accept()
  {
    var local = UdpAddress.Local().Select(x => x.Address).FirstOrDefault(IPAddress.Loopback);
    lock (_lock)
    {
      _movingTo = null;
      _isHost = true;
      _events.Started(new IPEndPoint(local, _net.LocalPort).ToString());
    }
  }

  /// <summary>
  /// Tries to connect to each place. The first that answers is used
  /// </summary>
  private void Connect(IEnumerable<IPEndPoint> places)
  {
    var request = new NetDataWriter();
    request.Put(Key);
    foreach (var place in places)
      _net.Connect(place, request);
  }

  /// <summary>
  /// Tells the host where else this computer can be reached, in case it is the next host. It is the first message, and not in the request
  /// to connect, so that only someone who answered gets to know it
  /// </summary>
  private void SendPlaces(NetPeer peer)
  {
    var places = new NetDataWriter();
    places.Put(string.Join(',', UdpAddress.Local().Take(UdpAddress.MaxPlaces - 1).Select(x => new IPEndPoint(x.Address, _net.LocalPort))));
    peer.Send(places, DeliveryMethod.ReliableOrdered);
  }

  /// <summary>
  /// Finds the computer behind a name and connects to it
  /// </summary>
  private async Task LookUpAsync(DnsEndPoint name)
  {
    try
    {
      var found = await Dns.GetHostAddressesAsync(name.Host).ConfigureAwait(false);
      if (found.Length > 0)
      {
        lock (_lock)
          _attempts += _attempts > 0 ? found.Length - 1 : 0;
        Connect(found.Select(x => new IPEndPoint(x, name.Port)));
        return;
      }
    }
    catch (Exception exception) when (exception is SocketException or ArgumentException or InvalidOperationException)
    {
      // There is no such name, or this was disposed in the meantime
    }
    OnAttemptFailed(SessionReason.NotFound);
  }

  /// <summary>
  /// One of the places could not be reached
  /// </summary>
  private void OnAttemptFailed(SessionReason reason)
  {
    lock (_lock)
    {
      if (_movingTo != null)
        _tryAgain = true;
      else if (_attempts > 0 && --_attempts == 0)
        Fail(reason);
    }
  }

  /// <summary>
  /// Reports that this does not work, and nothing after it
  /// </summary>
  private void Fail(SessionReason reason)
  {
    lock (_lock)
    {
      if (!_isSilent)
        _events.Failed(reason);
      _isSilent = true;
    }
  }

  /// <summary>
  /// Finds the other side of a connection
  /// </summary>
  private NetPeer? Find(int connection)
  {
    lock (_lock)
      return _connections.TryGetValue(connection, out var found) ? found.Peer : null;
  }

  /// <summary>
  /// Turns LiteNetLib's reasons into ours
  /// </summary>
  private static SessionReason ReadReason(DisconnectInfo info)
  {
    switch (info.Reason)
    {
      case DisconnectReason.RemoteConnectionClose or DisconnectReason.ConnectionRejected:
        // Without a reason the other side was closed as a whole
        if (info.AdditionalData.IsNull || !info.AdditionalData.TryGetByte(out var reason))
          return SessionReason.Left;
        return Enum.IsDefined((SessionReason)reason) ? (SessionReason)reason : SessionReason.Error;
      case DisconnectReason.InvalidProtocol:
        return SessionReason.WrongVersion;
      case DisconnectReason.ConnectionFailed or DisconnectReason.UnknownHost:
        return SessionReason.NotFound;
      default:
        return SessionReason.TimedOut;
    }
  }

  /// <inheritdoc />
  void INetEventListener.OnConnectionRequest(ConnectionRequest request)
  {
    bool isHost;
    lock (_lock)
      isHost = _isHost && !_isSilent;

    // Without an answer they ask again, which is right for a next host who is not the host yet
    if (!isHost || _net.ConnectedPeersCount >= MaxConnections || !request.Data.TryGetString(out var key) || key != Key)
      request.RejectForce();
    else
      request.Accept(); // Calls OnPeerConnected before it returns
  }

  /// <inheritdoc />
  void INetEventListener.OnPeerConnected(NetPeer peer)
  {
    bool isWanted, isClient;
    lock (_lock)
      (isWanted, isClient) = (!_isSilent && (_isHost || _connections.Count == 0), !_isHost);
    if (isWanted && isClient)
      SendPlaces(peer); // Before the session knows, so it is ahead of everything it sends

    lock (_lock)
    {
      if (isWanted && !_isSilent)
      {
        var connection = new Connection(++_lastId, peer);
        if (isClient)
        {
          connection.Places = string.Empty; // Hosts do not say
          _host = peer.Address;
        }
        peer.Tag = connection;
        _connections.Add(connection.Id, connection);
        _attempts = 0;
        _movingTo = null;
        _events.Connected(connection.Id);
        return;
      }
    }
    peer.Disconnect(); // The same host at another place
  }

  /// <inheritdoc />
  void INetEventListener.OnPeerDisconnected(NetPeer peer, DisconnectInfo info)
  {
    if (info.Reason == DisconnectReason.DisconnectPeerCalled)
      return;
    if (peer.Tag is not Connection connection)
    {
      OnAttemptFailed(ReadReason(info));
      return;
    }

    lock (_lock)
      if (_connections.Remove(connection.Id) && !_isSilent)
        _events.Disconnected(connection.Id, ReadReason(info));
  }

  /// <inheritdoc />
  void INetEventListener.OnNetworkReceive(NetPeer peer, NetPacketReader reader, byte channelNumber, DeliveryMethod deliveryMethod)
  {
    // A timeout comes from another thread, and nothing may come after it
    lock (_lock)
    {
      if (peer.Tag is not Connection connection || !_connections.ContainsKey(connection.Id) || _isSilent)
        return;
      if (connection.Places == null && deliveryMethod == DeliveryMethod.ReliableOrdered)
        connection.Places = reader.TryGetString(out var places) ? places : string.Empty; // See SendPlaces
      else
        _events.Received(connection.Id, reader.GetRemainingBytesSpan());
    }
  }

  /// <inheritdoc />
  void INetEventListener.OnNetworkLatencyUpdate(NetPeer peer, int latency)
  {
    lock (_lock)
      if (peer.Tag is Connection connection)
        connection.Ping = peer.RoundTripTime;
  }

  /// <inheritdoc />
  void INetEventListener.OnNetworkError(IPEndPoint endPoint, SocketError socketError)
  {
    // Can be a moment without network. If it stays that way the connections time out
  }

  /// <inheritdoc />
  void INetEventListener.OnNetworkReceiveUnconnected(IPEndPoint remoteEndPoint, NetPacketReader reader, UnconnectedMessageType messageType)
  {
  }

  /// <summary>
  /// One open connection
  /// </summary>
  /// <param name="id">Its number</param>
  /// <param name="peer">The other side</param>
  private sealed class Connection(int id, NetPeer peer)
  {
    /// <summary>
    /// Its number
    /// </summary>
    public int Id { get; } = id;

    /// <summary>
    /// The other side
    /// </summary>
    public NetPeer Peer { get; } = peer;

    /// <summary>
    /// Where the other side says it can be reached, null until it did
    /// </summary>
    public string? Places { get; set; }

    /// <summary>
    /// The milliseconds to the other side and back, null until it was measured
    /// </summary>
    public int? Ping { get; set; }
  }
}
