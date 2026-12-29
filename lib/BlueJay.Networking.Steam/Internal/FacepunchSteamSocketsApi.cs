using Steamworks;
using Steamworks.Data;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// Steam's connections between players through Facepunch.Steamworks
/// </summary>
internal sealed class FacepunchSteamSocketsApi : ISteamSocketsApi
{
  /// <summary>
  /// Tells our connections apart from others the game may make with Steam itself
  /// </summary>
  private const int VirtualPort = 71;

  /// <summary>
  /// The bytes that may wait to be sent over one connection. Steam's own limit has room for only one message of the largest size
  /// </summary>
  private const int SendBufferSize = 8 * 1024 * 1024;

  /// <summary>
  /// The connections that were not closed yet
  /// </summary>
  private readonly Dictionary<uint, OpenConnection> _open = new();

  /// <inheritdoc />
  public void Prepare()
  {
    SteamNetworkingUtils.InitRelayNetworkAccess();
    if (SteamNetworkingUtils.SendBufferSize < SendBufferSize)
      SteamNetworkingUtils.SendBufferSize = SendBufferSize;
  }

  /// <inheritdoc />
  public IDisposable? Listen(ISteamSocketEvents events)
  {
    try
    {
      return new Listener(this, events);
    }
    catch (ArgumentException)
    {
      return null; // Facepunch's answer when Steam gives no socket
    }
  }

  /// <inheritdoc />
  public uint Connect(ulong user, ISteamSocketEvents events)
  {
    var open = new OpenConnection(events);
    try
    {
      open.Manager = SteamNetworkingSockets.ConnectRelay(user, VirtualPort, open);
    }
    catch (ArgumentException)
    {
      return 0; // Facepunch's answer when Steam gives no connection
    }
    _open.Add(open.Id, open);
    return open.Id;
  }

  /// <inheritdoc />
  public bool Accept(uint connection) => _open.TryGetValue(connection, out var open) && open.Manager.Connection.Accept() == Result.OK;

  /// <inheritdoc />
  public void Close(uint connection, int reason)
  {
    if (_open.Remove(connection, out var open))
      open.Manager.Connection.Close(false, reason, string.Empty);
  }

  /// <inheritdoc />
  public unsafe bool Send(uint connection, ReadOnlySpan<byte> data, Delivery delivery)
  {
    if (!_open.TryGetValue(connection, out var open))
      return false;
    fixed (byte* start = data)
      return open.Manager.Connection.SendMessage(
        (IntPtr)start, data.Length, delivery == Delivery.Reliable ? SendType.Reliable : SendType.Unreliable) == Result.OK;
  }

  /// <inheritdoc />
  public bool Receive(uint connection) => _open.TryGetValue(connection, out var open) && open.Manager.Receive(1, false) > 0;

  /// <inheritdoc />
  public int? GetPing(uint connection)
    => _open.TryGetValue(connection, out var open) && open.Manager.Connection.QuickStatus().Ping is >= 0 and var ping ? ping : null;

  /// <summary>
  /// Tells why a connection ended
  /// </summary>
  private static void ReportEnd(ISteamSocketEvents events, uint connection, ConnectionInfo info)
    => events.OnEnded(connection, info.State == ConnectionState.ClosedByPeer, (int)info.EndReason);

  /// <summary>
  /// One connection. Those that others made have a manager too, only to read them one at a time: Facepunch reads all connections of a
  /// socket together, and then there is no way to leave one player's messages with Steam
  /// </summary>
  /// <param name="events">What to report to</param>
  private sealed class OpenConnection(ISteamSocketEvents events) : IConnectionManager
  {
    /// <summary>
    /// Reads from the connection
    /// </summary>
    public ConnectionManager Manager = null!;

    /// <summary>
    /// What Steam knows the connection by
    /// </summary>
    public uint Id => Manager.Connection.Id;

    /// <inheritdoc />
    public void OnConnecting(ConnectionInfo info) { }

    /// <inheritdoc />
    public void OnConnected(ConnectionInfo info) => events.OnConnected(Id);

    /// <inheritdoc />
    public void OnDisconnected(ConnectionInfo info) => ReportEnd(events, Id, info);

    /// <inheritdoc />
    public unsafe void OnMessage(IntPtr data, int size, long messageNum, long recvTime, int channel)
      => events.OnReceived(Id, new ReadOnlySpan<byte>((void*)data, size));
  }

  /// <summary>
  /// The socket others connect to
  /// </summary>
  private sealed class Listener : ISocketManager, IDisposable
  {
    /// <summary>
    /// Where the connections are
    /// </summary>
    private readonly FacepunchSteamSocketsApi _api;

    /// <summary>
    /// What to report to
    /// </summary>
    private readonly ISteamSocketEvents _events;

    /// <summary>
    /// The socket
    /// </summary>
    private readonly SocketManager _socket;

    /// <summary>
    /// Opens the socket
    /// </summary>
    public Listener(FacepunchSteamSocketsApi api, ISteamSocketEvents events)
    {
      _api = api;
      _events = events;
      _socket = SteamNetworkingSockets.CreateRelaySocket(VirtualPort, this);
    }

    /// <inheritdoc />
    public void OnConnecting(Connection connection, ConnectionInfo info)
    {
      var open = new OpenConnection(_events);
      open.Manager = new ConnectionManager { Connection = connection, Interface = open };
      _api._open[connection.Id] = open;
      _events.OnConnecting(connection.Id, info.Identity.SteamId);
    }

    /// <inheritdoc />
    public void OnConnected(Connection connection, ConnectionInfo info) => _events.OnConnected(connection.Id);

    /// <inheritdoc />
    public void OnDisconnected(Connection connection, ConnectionInfo info) => ReportEnd(_events, connection.Id, info);

    /// <inheritdoc />
    public void OnMessage(Connection connection, NetIdentity identity, IntPtr data, int size, long messageNum, long recvTime, int channel) { }

    /// <inheritdoc />
    public void Dispose()
    {
      if (SteamClient.IsValid)
        _socket.Close();
    }
  }
}
