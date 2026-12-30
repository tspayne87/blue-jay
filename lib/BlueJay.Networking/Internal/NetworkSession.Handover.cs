using System.Security.Cryptography;
using BlueJay.Networking.Events;

namespace BlueJay.Networking.Internal;

/// <content>
/// Going on with another host. The host always says in advance who that is, so nobody has to agree on it once the host is gone:
/// <list type="number">
/// <item>A host that leaves tells everyone and goes on without the game until each client settled, which means that nothing more comes
/// from it. Then it passes the requests it did not handle to the next host and says goodbye. A host that vanishes skips all this.</item>
/// <item>The next host starts accepting connections. It treats the others as absent, and keeps what they miss.</item>
/// <item>The others connect to it and show the token they got when joining. Until that worked they keep what they want to send.</item>
/// </list>
/// </content>
internal sealed partial class NetworkSession : ILeaving
{
  /// <summary>
  /// The bytes in a token
  /// </summary>
  private const int TokenSize = 16;

  /// <summary>
  /// Counted on top of each request, so that many tiny ones do not count as nothing
  /// </summary>
  private const int RequestOverhead = 64;

  /// <summary>
  /// How long a player has to reach the next host, and how long that waits for them
  /// </summary>
  private static readonly TimeSpan MoveTimeout = TimeSpan.FromSeconds(10);

  /// <summary>
  /// The longest a host that is leaving goes on: a goodbye's time for the clients to settle, and half of that for them to answer
  /// </summary>
  internal static readonly TimeSpan HandoverTimeout = GoodbyeTimeout * 1.5;

  /// <summary>
  /// What each player can prove who they are with. The host and the next host know them all
  /// </summary>
  private readonly Dictionary<int, byte[]> _tokens = new();

  /// <summary>
  /// Requests a leaving host got and did not handle, with who sent them. They are handled by the next host
  /// </summary>
  private readonly List<(int Sender, ushort Id, ReadOnlyMemory<byte> Data)> _requests = new();

  /// <summary>
  /// The bytes in <see cref="_requests"/> by who sent them
  /// </summary>
  private readonly Dictionary<int, long> _requestBytes = new();

  /// <summary>
  /// Client only: messages that could not be sent, for the next host
  /// </summary>
  private readonly List<HeldMessage> _held = new();

  /// <summary>
  /// Client only: the bytes in <see cref="_held"/>, to bound what piles up while the host changes
  /// </summary>
  private long _heldBytes;

  /// <summary>
  /// Host only: clients that did not settle yet, while this host leaves
  /// </summary>
  private readonly HashSet<int> _unsettled = new();

  /// <summary>
  /// Host only: players who did not come back after the host changed, and what they missed since
  /// </summary>
  private readonly Dictionary<NetworkPlayer, KeptPackets> _absent = new();

  /// <summary>
  /// Client only: the local player's own token
  /// </summary>
  private byte[] _token = [];

  /// <summary>
  /// Who takes over when the host is gone, null when nobody can
  /// </summary>
  private NetworkPlayer? _nextHost;

  /// <summary>
  /// Where the next host can be reached, without the connector's name
  /// </summary>
  private string _nextAddress = string.Empty;

  /// <summary>
  /// Client only: what others need to join at the host this is moving to, without the connector's name
  /// </summary>
  private string _movedAddress = string.Empty;

  /// <summary>
  /// Host only: if the game left and this only goes on to hand over
  /// </summary>
  private bool _isHandingOver;

  /// <summary>
  /// Host only: until when the clients can settle
  /// </summary>
  private long _handoverDeadline;

  /// <summary>
  /// Host only: says goodbye once everything was handed over
  /// </summary>
  private LeavingLink? _goodbye;

  /// <summary>
  /// Client only: if the old host is gone and the next one is not there yet
  /// </summary>
  private bool _isMoving;

  /// <summary>
  /// Until when a host that is leaving has to be gone, then until when the next one has to be reached, or on that host, until when the
  /// others have to come back
  /// </summary>
  private long _moveDeadline;

  /// <summary>
  /// Why the old host is gone
  /// </summary>
  private SessionReason _lostReason;

  /// <summary>
  /// Host only: if nobody came back after the last host vanished, so maybe that was this computer's own connection
  /// </summary>
  private bool _isMaybeCutOff;

  /// <summary>
  /// Host: picks the player who takes over, and tells everyone when it is someone else than before
  /// </summary>
  /// <param name="joined">A player who just joined and does not know yet</param>
  private void ChooseNextHost(NetworkPlayer? joined = null)
  {
    if (!_hostOptions.KeepWhenHostLeaves)
      return;

    NetworkPlayer? next = null;
    foreach (var player in _players)
      if (_clients.ContainsKey(player.Connection) && _link!.GetAddress(player.Connection) is { } address)
      {
        (next, _nextAddress) = (player, address);
        break;
      }

    var changed = next != _nextHost;
    _nextHost = next;
    if (next == null)
      return;

    // First the tokens, so the next host has them whenever the others think it is the next host
    if (changed)
    {
      if (_isHandingOver)
        _link!.HandOver(next.Connection);
      foreach (var player in _players)
        SendToken(player);
      TellClients(NextHost());
    }
    else if (joined != null)
    {
      SendToken(joined);
      SendTo(joined, NextHost(), Delivery.Reliable);
    }
  }

  /// <summary>
  /// Host: builds the packet that says who the next host is
  /// </summary>
  private ReadOnlySpan<byte> NextHost() => _writer.Start(PacketKind.NextHost).Number(_nextHost!.Id).Text(_nextAddress).Packet;

  /// <summary>
  /// Host: gives the next host another player's token
  /// </summary>
  private void SendToken(NetworkPlayer player)
  {
    if (player != _nextHost && _tokens.TryGetValue(player.Id, out var token))
      SendTo(_nextHost!, _writer.Start(PacketKind.Token).Number(player.Id).Bytes(token).Packet, Delivery.Reliable);
  }

  /// <summary>
  /// Host: the game left, and someone else can take over
  /// </summary>
  private void StartHandover()
  {
    _isHandingOver = true;
    IsJoinable = false;
    _handoverDeadline = After(GoodbyeTimeout);
    if (_nextHost != null)
      _link!.HandOver(_nextHost.Connection);
    foreach (var player in _clients.Values)
      TellLeaving(player);
  }

  /// <summary>
  /// Host: tells a client that the host is about to leave
  /// </summary>
  private void TellLeaving(NetworkPlayer player)
  {
    _unsettled.Add(player.Connection);
    Send(player.Connection, _writer.Start(PacketKind.HostLeaving).Packet, Delivery.Reliable);
  }

  /// <summary>
  /// Host: goes on handing over, passing on what the clients sent before they knew
  /// </summary>
  bool ILeaving.Update(long now)
  {
    if (_goodbye != null)
      return _goodbye.Update(now);

    UpdateLink();
    for (var count = Waiting; count > 0 && HandleNext(); --count) { }
    if (State != NetworkState.Hosting)
      return true; // The connector stopped working
    CheckStuck(now);
    if (_unsettled.Count + _absent.Count > 0 && now < _handoverDeadline)
      return false;

    if (_nextHost != null)
      foreach (var (sender, id, data) in _requests)
        SendTo(_nextHost, _writer.Start(PacketKind.Request).Number(sender).Number(id).Bytes(data.Span).Packet, Delivery.Reliable);
    _goodbye = SayGoodbyeToAll([.. _clients.Keys], SessionReason.HostLeft, now + Ticks(HandoverTimeout - GoodbyeTimeout));
    if (_goodbye != null)
      return false;
    State = NetworkState.Offline;
    return true;
  }

  /// <summary>
  /// Host: stops handing over. Clients that notice go to the next host by themselves
  /// </summary>
  void IDisposable.Dispose()
  {
    if (_goodbye != null)
      _goodbye.Dispose();
    else if (State == NetworkState.Hosting)
    {
      foreach (var connection in _clients.Keys)
        _link!.Disconnect(connection, SessionReason.HostLeft);
      _link!.Dispose();
    }
    State = NetworkState.Offline;
  }

  /// <summary>
  /// Client: the host is gone, and there is a next one
  /// </summary>
  /// <param name="reason">Why it is gone</param>
  private void ChangeHost(SessionReason reason)
  {
    State = NetworkState.ChangingHost;
    _isMoving = true;
    _lostReason = reason;
    _moveDeadline = After(MoveTimeout);
    _stuck.Clear();
    _inbox!.Forget(_hostConnection);
    _hostConnection = 0;
    if (_nextHost == LocalPlayer)
      _link!.TakeOver(_hostOptions);
    else
      _movedAddress = _link!.MoveTo(_nextAddress);
  }

  /// <summary>
  /// Client: goes on without a host that is still connected
  /// </summary>
  private void LoseHost()
  {
    if (_nextHost == null)
    {
      End(SessionReason.HostLeft);
      return;
    }
    Close(_hostConnection, SessionReason.Left);
    ChangeHost(SessionReason.HostLeft);
  }

  /// <summary>
  /// Host: keeps a request for the next host. Everyone has an equal part of the space
  /// </summary>
  /// <returns>Will return false if the player already filled theirs</returns>
  private bool KeepRequest(int sender, ushort id, ReadOnlyMemory<byte> data)
  {
    if (_requestBytes.GetValueOrDefault(sender) >= _options.MaxWaitingBytes / _hostOptions.MaxPlayers)
      return false;
    AddRequest(sender, id, data);
    return true;
  }

  /// <summary>
  /// Client: takes a request from the host that is leaving. Allows all that <see cref="KeepRequest"/> does, where the last request of
  /// each player can go over the limit
  /// </summary>
  /// <returns>Will return false if there are more than any host would keep</returns>
  private bool TakeRequest(int sender, ushort id, ReadOnlyMemory<byte> data)
  {
    var most = _options.MaxWaitingBytes + _hostOptions.MaxPlayers * (long)(NetworkLimits.MaxReliableSize + RequestOverhead);
    var isOneMore = !_requestBytes.ContainsKey(sender) && _requestBytes.Count >= NetworkLimits.MaxPlayers;
    if (isOneMore || _requestBytes.Values.Sum() >= most)
      return false;
    AddRequest(sender, id, data);
    return true;
  }

  /// <summary>
  /// Adds a request for the next host
  /// </summary>
  private void AddRequest(int sender, ushort id, ReadOnlyMemory<byte> data)
  {
    _requests.Add((sender, id, data));
    _requestBytes[sender] = _requestBytes.GetValueOrDefault(sender) + data.Length + RequestOverhead;
  }

  /// <summary>
  /// Client: tries to reach the next host again
  /// </summary>
  private void Move()
  {
    _stuck.Clear();
    _inbox!.Forget(_hostConnection);
    _hostConnection = 0;
    _movedAddress = _link!.MoveTo(_nextAddress);
  }

  /// <summary>
  /// Client: builds the packet that introduces us to the next host
  /// </summary>
  private ReadOnlySpan<byte> Rejoin()
    => _writer.Start(PacketKind.Rejoin).Number(LocalPlayer.Id).Bytes(_token).Flag(LocalPlayer.IsReady).Packet;

  /// <summary>
  /// Client: the next host let us in
  /// </summary>
  /// <param name="current">Who is in the session now, for that host</param>
  private void OnMoved(NetworkPlayer[] current)
  {
    var old = HostPlayer;
    var host = _nextHost!;

    // The objects the game knows stay the same. Who came or went without us hearing of it only happens when the host vanished
    var before = _players;
    ReplaceHost(old, host, current.Select(x => before.FirstOrDefault(y => y.Id == x.Id && y != old) ?? x).ToArray());
    _isMoving = false;
    _nextHost = null; // Not known yet who is next
    _tokens.Clear();
    Address = new NetworkAddress(_connector, _movedAddress);
    State = NetworkState.Joined;

    Raise(new PlayerLeftEvent(old, LeftReason));
    foreach (var player in before)
      if (player != old && !_players.Contains(player))
        Raise(new PlayerLeftEvent(player, SessionReason.Left));
    foreach (var player in _players)
      if (!before.Contains(player))
        Raise(new PlayerJoinedEvent(player));
    for (var i = 0; i < current.Length; ++i)
      if (_players[i] is { IsLocal: false } player && player.IsReady != current[i].IsReady)
      {
        player.IsReady = current[i].IsReady;
        Raise(new PlayerChangedEvent(player));
      }
    Raise(new HostChangedEvent(old, host));

    // It can have changed since we told the new host
    Send(_hostConnection, _writer.Start(PacketKind.Ready).Flag(LocalPlayer.IsReady).Packet, Delivery.Reliable);

    // Sending can fail again, which keeps them for later
    var held = _held.ToArray();
    _held.Clear();
    _heldBytes = 0;
    foreach (var message in held)
      if (message.Player == null || FindPlayer(message.Player.Id) == message.Player)
        SendMessageToHost(message.Receiver, message.Player, message.Id, message.Data, Delivery.Reliable);
  }

  /// <summary>
  /// The local player is the host from now on
  /// </summary>
  /// <param name="address">What others need to join</param>
  private void OnTakenOver(NetworkAddress address)
  {
    var old = HostPlayer;
    ReplaceHost(old, LocalPlayer, _players.Where(x => x != old).ToArray());
    _isMoving = false;
    _nextHost = null;
    Address = address;
    State = NetworkState.Hosting;
    if (!IsJoinable)
      _link!.SetJoinable(false);

    // The old host may have let in others we never heard of, and someone else may know their ids
    if (_lostReason == SessionReason.TimedOut)
      for (var i = 0; i < MaxPending; ++i)
        _nextId = IdAfter(_nextId);

    // What the others need to know first is who is here right now, and everything after that adds to it
    foreach (var player in _players)
      if (!player.IsLocal)
      {
        // Without their token they cannot come back, so nobody can in their place either
        _tokens.TryAdd(player.Id, RandomNumberGenerator.GetBytes(TokenSize));
        _absent.Add(player, new KeptPackets(_options.MaxWaitingBytes));
      }
    foreach (var (player, kept) in _absent)
      kept.Add(Welcome(player));
    _moveDeadline = After(MoveTimeout);
    _isMaybeCutOff = _lostReason == SessionReason.TimedOut && _absent.Count > 0;

    Raise(new PlayerLeftEvent(old, LeftReason));
    Raise(new HostChangedEvent(old, LocalPlayer));

    foreach (var (sender, id, data) in _requests)
      if (FindPlayer(sender) is { } player)
        RaiseMessage(player, id, data);
    _requests.Clear();
    _requestBytes.Clear();
    foreach (var message in _held)
      if (message.Receiver == MessageReceiver.Host)
        RaiseMessage(LocalPlayer, message.Id, message.Data);
      else if (message.Player == null || FindPlayer(message.Player.Id) == message.Player)
        SendMessage(LocalPlayer, message.Player, message.Id, message.Data, Delivery.Reliable);
    _held.Clear();
    _heldBytes = 0;
  }

  /// <summary>
  /// Host: someone who was in the session before the host changed is back
  /// </summary>
  /// <returns>Will return false if the packet makes no sense</returns>
  private bool OnRejoin(int connection, ref PacketReader reader)
  {
    var id = reader.Number();
    var token = reader.Bytes(TokenSize);
    var ready = reader.Byte();
    if (!reader.IsComplete || ready > 1)
      return false;

    var player = FindPlayer(id);
    if (player == null || !_absent.TryGetValue(player, out var kept) || !CryptographicOperations.FixedTimeEquals(token, _tokens[id]))
      return Refuse(connection, SessionReason.NotAllowed);

    _pending.Remove(connection);
    _absent.Remove(player);
    _inbox!.Trust(connection);
    _isMaybeCutOff = false;
    player.Connection = connection;
    _clients.Add(connection, player);
    foreach (var packet in kept.Packets)
      Send(connection, packet, Delivery.Reliable);

    if (player.IsReady != (ready == 1))
    {
      player.IsReady = ready == 1;
      Raise(new PlayerChangedEvent(player));
      TellReady(player);
    }
    ChooseNextHost(player);
    if (_isHandingOver)
      TellLeaving(player);
    return true;
  }

  /// <summary>
  /// Host: gives up on players who did not come back, or missed too much to keep
  /// </summary>
  private void CheckAbsent(long now)
  {
    if (_absent.Count == 0)
      return;
    foreach (var player in _players)
      if (_absent.TryGetValue(player, out var kept) && (now >= _moveDeadline || kept.IsFull))
        RemovePlayer(player, SessionReason.TimedOut);
  }

  /// <summary>
  /// Makes another player the host
  /// </summary>
  private void ReplaceHost(NetworkPlayer old, NetworkPlayer host, NetworkPlayer[] players)
  {
    old.IsHost = false;
    host.IsHost = true;
    foreach (var player in players)
      player.Connection = 0;
    SetPlayers(players);
  }

  /// <summary>
  /// What to say about the old host
  /// </summary>
  private SessionReason LeftReason => _lostReason == SessionReason.TimedOut ? SessionReason.TimedOut : SessionReason.Left;

  /// <summary>
  /// A message that waits for the next host
  /// </summary>
  /// <param name="Receiver">Who it is for</param>
  /// <param name="Player">The player it is for, for <see cref="MessageReceiver.Player"/></param>
  /// <param name="Id">The id of its type</param>
  /// <param name="Data">What the type wrote</param>
  private readonly record struct HeldMessage(MessageReceiver Receiver, NetworkPlayer? Player, ushort Id, byte[] Data);

  /// <summary>
  /// The packets a player missed
  /// </summary>
  /// <param name="limit">The most bytes to keep</param>
  private sealed class KeptPackets(int limit)
  {
    /// <summary>
    /// How many bytes are kept
    /// </summary>
    private int _bytes;

    /// <summary>
    /// The packets, in order
    /// </summary>
    public List<byte[]> Packets { get; } = new();

    /// <summary>
    /// If something did not fit, so the player cannot come back
    /// </summary>
    public bool IsFull { get; private set; }

    /// <summary>
    /// Keeps a packet
    /// </summary>
    public void Add(ReadOnlySpan<byte> packet)
    {
      // Checked before adding, so a message of any size fits when there is room
      IsFull |= _bytes >= limit;
      if (IsFull)
        return;
      _bytes += packet.Length;
      Packets.Add(packet.ToArray());
    }
  }
}
