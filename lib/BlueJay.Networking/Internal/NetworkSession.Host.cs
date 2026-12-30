using System.Security.Cryptography;
using BlueJay.Networking.Events;

namespace BlueJay.Networking.Internal;

/// <content>
/// What only the host does: letting players in, and passing messages on
/// </content>
internal sealed partial class NetworkSession
{
  /// <summary>
  /// Connections that did not say hello yet, until when they can, and where they come from
  /// </summary>
  private readonly Dictionary<int, (long Deadline, string Source)> _pending = new();

  /// <summary>
  /// Connections that were refused or kicked, until when they can answer the goodbye, and why
  /// </summary>
  private readonly Dictionary<int, (long Deadline, SessionReason Reason)> _closing = new();

  /// <summary>
  /// The players by their connection
  /// </summary>
  private readonly Dictionary<int, NetworkPlayer> _clients = new();

  /// <summary>
  /// The id to try first for the next player. A client keeps track of it too, in case it becomes the host
  /// </summary>
  private int _nextId;

  /// <summary>
  /// Someone connected. They have to say hello before they are a player
  /// </summary>
  private void OnClientConnected(int connection)
  {
    var source = _link!.GetSource(connection);
    if (State == NetworkState.Hosting && MakeRoom(source))
      _pending.Add(connection, (After(HelloTimeout), source));
    else
      Close(connection, SessionReason.Full);
  }

  /// <summary>
  /// Makes sure one more connection can wait to say hello. When there are too many, whoever has the most of them loses the oldest, so
  /// one computer cannot keep the others out
  /// </summary>
  /// <param name="source">Where the new connection comes from</param>
  /// <returns>Will return false if there is no room for it</returns>
  private bool MakeRoom(string source)
  {
    if (_pending.Count < MaxPending + _absent.Count)
      return true;

    var most = _pending.GroupBy(x => x.Value.Source).MaxBy(x => x.Count())!;
    if (most.Count() <= _pending.Values.Count(x => x.Source == source) + 1)
      return false;
    var oldest = most.MinBy(x => x.Value.Deadline).Key;
    _pending.Remove(oldest);
    Close(oldest, SessionReason.Full);
    return true;
  }

  /// <summary>
  /// A connection is gone
  /// </summary>
  private void OnClientDisconnected(int connection, SessionReason reason)
  {
    // A client could claim any reason, so only the ones about the connection itself are used
    _pending.Remove(connection);
    _closing.Remove(connection);
    if (_clients.TryGetValue(connection, out var player))
      RemovePlayer(player, reason is SessionReason.TimedOut or SessionReason.Error ? reason : SessionReason.Left);
    _inbox!.Forget(connection);
  }

  /// <summary>
  /// A connection sent something
  /// </summary>
  /// <returns>Will return false if the packet makes no sense</returns>
  private bool OnClientPacket(int connection, PacketKind kind, Delivery delivery, byte[] packet)
  {
    if (_clients.TryGetValue(connection, out var player))
      return OnPlayerPacket(player, kind, delivery, packet);
    if (_pending.ContainsKey(connection))
      return OnHello(connection, kind, delivery, packet);

    // Refused or kicked, only the answer to the goodbye matters
    if (kind == PacketKind.Goodbye && _closing.Remove(connection, out var closing))
      Close(connection, closing.Reason);
    return true;
  }

  /// <summary>
  /// A new connection introduces itself
  /// </summary>
  /// <returns>Will return false if the packet makes no sense</returns>
  private bool OnHello(int connection, PacketKind kind, Delivery delivery, byte[] packet)
  {
    if (kind == PacketKind.Goodbye)
    {
      _pending.Remove(connection);
      Close(connection, SessionReason.Left);
      return true;
    }

    var reader = new PacketReader(packet.AsSpan(1));
    if (kind == PacketKind.Rejoin && delivery == Delivery.Reliable)
      return OnRejoin(connection, ref reader);
    if (kind != PacketKind.Hello || delivery != Delivery.Reliable || reader.Rest.Length <= Marker.Length || !reader.Rest.StartsWith(Marker))
      return false;
    reader = new PacketReader(reader.Rest[Marker.Length..]);

    // The rest can look different in another version, so this comes first
    if (reader.Byte() != ProtocolVersion)
      return Refuse(connection, SessionReason.WrongVersion);

    var gameId = reader.Text();
    var gameVersion = reader.Text();
    var name = CleanName(reader.Text());
    if (!reader.IsComplete)
      return false;

    if (gameId != _options.GameId)
      return Refuse(connection, SessionReason.WrongGame);
    if (gameVersion != _options.GameVersion)
      return Refuse(connection, SessionReason.WrongVersion);
    if (!IsJoinable)
      return Refuse(connection, SessionReason.NotJoinable);
    if (_players.Length >= _hostOptions.MaxPlayers)
      return Refuse(connection, SessionReason.Full);

    var player = new NetworkPlayer(TakeId(), name, false, false) { Connection = connection };
    _tokens[player.Id] = RandomNumberGenerator.GetBytes(TokenSize);
    _players = [.. _players, player];
    if (!_link!.Send(connection, Welcome(player), Delivery.Reliable))
    {
      _players = _players.Where(x => x != player).ToArray();
      _tokens.Remove(player.Id);
      return false;
    }

    _pending.Remove(connection);
    _isMaybeCutOff = false;
    TellClients(_writer.Start(PacketKind.PlayerJoined).Number(player.Id).Text(player.Name).Packet);
    _inbox!.Trust(connection);
    _clients.Add(connection, player);
    Raise(new PlayerJoinedEvent(player));
    ChooseNextHost(player);
    return true;
  }

  /// <summary>
  /// A player sent something
  /// </summary>
  /// <param name="player">The player</param>
  /// <param name="kind">What it is</param>
  /// <param name="delivery">How it was sent</param>
  /// <param name="packet">The whole packet</param>
  /// <returns>Will return false if the packet makes no sense</returns>
  private bool OnPlayerPacket(NetworkPlayer player, PacketKind kind, Delivery delivery, byte[] packet)
  {
    var reader = new PacketReader(packet.AsSpan(1));
    switch (kind)
    {
      case PacketKind.Goodbye:
        RemovePlayer(player, SessionReason.Left);
        Close(player.Connection, SessionReason.Left);
        return true;

      case PacketKind.Ready:
        var ready = reader.Byte();
        if (!reader.IsComplete || ready > 1)
          return false;
        if (player.IsReady != (ready == 1))
        {
          player.IsReady = ready == 1;
          Raise(new PlayerChangedEvent(player));
          TellReady(player);
        }
        return true;

      case PacketKind.ToHost or PacketKind.ToEveryone or PacketKind.ToPlayer:
        var target = kind == PacketKind.ToPlayer ? reader.Number() : -1;
        var id = (ushort)reader.Number();
        if (reader.IsBroken || !IsAllowed(reader.Rest.Length, delivery) || target == player.Id)
          return false;
        return OnPlayerMessage(player, kind, target, id, packet.AsMemory(packet.Length - reader.Rest.Length), delivery);

      case PacketKind.Settled:
        _unsettled.Remove(player.Connection);
        return reader.IsComplete;

      default:
        return false;
    }
  }

  /// <summary>
  /// Handles a player's message, and passes it on when it is not only for the host
  /// </summary>
  /// <param name="player">Who sent it</param>
  /// <param name="kind">Who it is for</param>
  /// <param name="target">The id of the player it is for, for <see cref="PacketKind.ToPlayer"/></param>
  /// <param name="id">The id of its type</param>
  /// <param name="data">What the type wrote</param>
  /// <param name="delivery">How it travels</param>
  /// <returns>Will return false if the player sent too much</returns>
  private bool OnPlayerMessage(
    NetworkPlayer player, PacketKind kind, int target, ushort id, ReadOnlyMemory<byte> data, Delivery delivery)
  {
    if (kind == PacketKind.ToPlayer && target != LocalPlayer.Id)
    {
      // Not read here, the player it is for does that. Someone who just left is no mistake of the sender
      if (!_types.TryGetValue(id, out var type) || type.Rule == NetworkRule.HostOnly)
        Report($"Message {id} is not known, or only the host can send it", player);
      else if (FindPlayer(target) is { } receiver)
        SendMessage(player, receiver, id, data.Span, delivery);
    }
    else if (kind == PacketKind.ToHost && _isHandingOver)
      return KeepRequest(player.Id, id, data); // For the next host
    else if (RaiseMessage(player, id, data) && kind == PacketKind.ToEveryone)
      SendMessage(player, null, id, data.Span, delivery);
    return true;
  }

  /// <summary>
  /// Sends a message to one client, or to all of them except who sent it
  /// </summary>
  /// <param name="sender">Who it is from</param>
  /// <param name="receiver">Who it is for, null for everyone</param>
  /// <param name="id">The id of its type</param>
  /// <param name="data">What the type wrote</param>
  /// <param name="delivery">How it travels</param>
  private void SendMessage(NetworkPlayer sender, NetworkPlayer? receiver, ushort id, ReadOnlySpan<byte> data, Delivery delivery)
  {
    var packet = StartMessage(PacketKind.Message, delivery).Number(sender.Id).Number(id).Bytes(data).Packet;
    if (receiver != null)
      SendTo(receiver, packet, delivery);
    else
      SendToAll(packet, delivery, sender);
  }

  /// <summary>
  /// Tells every client about a change
  /// </summary>
  private void TellClients(ReadOnlySpan<byte> packet) => SendToAll(packet, Delivery.Reliable, null);

  /// <summary>
  /// Tells every client except the player itself if a player is ready
  /// </summary>
  private void TellReady(NetworkPlayer player)
    => SendToAll(_writer.Start(PacketKind.PlayerReady).Number(player.Id).Flag(player.IsReady).Packet, Delivery.Reliable, player);

  /// <summary>
  /// Sends a packet to every client
  /// </summary>
  private void SendToAll(ReadOnlySpan<byte> packet, Delivery delivery, NetworkPlayer? except)
  {
    foreach (var player in _players)
      if (player != except)
        SendTo(player, packet, delivery);
  }

  /// <summary>
  /// Sends a packet to a client, or keeps it for one who did not come back yet
  /// </summary>
  private void SendTo(NetworkPlayer player, ReadOnlySpan<byte> packet, Delivery delivery)
  {
    if (_clients.ContainsKey(player.Connection))
      Send(player.Connection, packet, delivery);
    else if (delivery == Delivery.Reliable && _absent.TryGetValue(player, out var kept))
      kept.Add(packet);
  }

  /// <summary>
  /// Takes a player out of the session and tells the others. Does nothing if they are already out
  /// </summary>
  private void RemovePlayer(NetworkPlayer player, SessionReason reason)
  {
    if (!_clients.Remove(player.Connection) & !_absent.Remove(player))
      return;
    _stuck.Remove(player.Connection);
    _unsettled.Remove(player.Connection);
    _tokens.Remove(player.Id);
    _players = _players.Where(x => x != player).ToArray();
    Raise(new PlayerLeftEvent(player, reason));
    TellClients(_writer.Start(PacketKind.PlayerLeft).Number(player.Id).Byte((byte)reason).Packet);
    ChooseNextHost();
  }

  /// <summary>
  /// Builds what a client needs to know when it comes in
  /// </summary>
  private ReadOnlySpan<byte> Welcome(NetworkPlayer player)
  {
    _writer.Start(PacketKind.Welcome).Number(player.Id).Number(LocalPlayer.Id).Number(_nextId).Bytes(_tokens[player.Id])
      .Number(_hostOptions.MaxPlayers).Flag(IsJoinable).Text(_hostOptions.Name).Number(_players.Length);
    foreach (var other in _players)
      _writer.Number(other.Id).Flag(other.IsReady).Text(other.Name);
    return _writer.Packet;
  }

  /// <summary>
  /// Does not let a connection in
  /// </summary>
  /// <returns>Will return true, the packet itself was fine</returns>
  private bool Refuse(int connection, SessionReason reason)
  {
    _pending.Remove(connection);

    // The reason also arrives without waiting, only less surely
    var source = _link!.GetSource(connection);
    if (_closing.Keys.Count(x => _link.GetSource(x) == source) < MaxPending)
      SayGoodbye(connection, reason);
    else
      Close(connection, reason);
    return true;
  }

  /// <summary>
  /// Closes a connection once everything sent to it has arrived
  /// </summary>
  private void SayGoodbye(int connection, SessionReason reason)
  {
    if (_link!.Send(connection, Goodbye(reason), Delivery.Reliable))
      _closing[connection] = (After(GoodbyeTimeout), reason);
    else
      Close(connection, reason);
  }

  /// <summary>
  /// Picks an id for a new player. Ids go up and start over at the end, so one that was just freed is not used right away
  /// </summary>
  private int TakeId()
  {
    int id;
    do
    {
      id = _nextId;
      _nextId = IdAfter(id);
    } while (FindPlayer(id) != null);
    return id;
  }

  /// <summary>
  /// The id that comes after another
  /// </summary>
  private static int IdAfter(int id) => id == ushort.MaxValue ? 1 : id + 1;
}
