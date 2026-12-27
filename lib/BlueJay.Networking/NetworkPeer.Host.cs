using BlueJay.Networking.Events;
using BlueJay.Networking.Internal;

namespace BlueJay.Networking;

/// <content>
/// What only the host does: letting players in, and passing messages on
/// </content>
public sealed partial class NetworkPeer
{
  /// <summary>
  /// Connections that did not say hello yet, and until when they can
  /// </summary>
  private readonly Dictionary<int, long> _pending = new();

  /// <summary>
  /// Connections that were refused or kicked, until when they can answer the goodbye, and why
  /// </summary>
  private readonly Dictionary<int, (long Deadline, SessionReason Reason)> _closing = new();

  /// <summary>
  /// The players by their connection
  /// </summary>
  private readonly Dictionary<int, NetworkPlayer> _clients = new();

  /// <summary>
  /// Connections that could not take a reliable packet. A client uses this too, for the connection to the host
  /// </summary>
  private readonly HashSet<int> _stuck = new();

  /// <summary>
  /// The most players
  /// </summary>
  private int _maxPlayers;

  /// <summary>
  /// The id to try first for the next player
  /// </summary>
  private int _nextId;

  /// <summary>
  /// Someone connected. They have to say hello before they are a player
  /// </summary>
  private void OnClientConnected(int connection)
  {
    if (State == NetworkState.Hosting && _pending.Count < MaxPending)
      _pending.Add(connection, After(HelloTimeout));
    else
      Close(connection, SessionReason.Full);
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
      RemoveClient(player, reason is SessionReason.TimedOut or SessionReason.Error ? reason : SessionReason.Left);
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
    if (_players.Length >= _maxPlayers)
      return Refuse(connection, SessionReason.Full);

    var player = new NetworkPlayer(TakeId(), name, false, false) { Connection = connection };
    _writer.Start(PacketKind.Welcome).Number(player.Id).Number(HostPlayer.Id).Number(_players.Length + 1);
    foreach (var other in _players.Append(player))
      _writer.Number(other.Id).Byte(other.IsReady ? (byte)1 : (byte)0).Text(other.Name);
    if (!_link!.Send(connection, _writer.Packet, Delivery.Reliable))
      return false;

    TellClients(_writer.Start(PacketKind.PlayerJoined).Number(player.Id).Text(player.Name).Packet);
    _pending.Remove(connection);
    _inbox!.Trust(connection);
    _clients.Add(connection, player);
    _players = [.. _players, player];
    Raise(new PlayerJoinedEvent(player));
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
        RemoveClient(player, SessionReason.Left);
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
        if (reader.IsBroken || !IsAllowed(reader.Rest.Length, delivery) || target == HostPlayer.Id || target == player.Id)
          return false;

        if (kind == PacketKind.ToPlayer)
        {
          // Not read here, the player it is for does that. Someone who just left is no mistake of the sender
          if (!_types.TryGetValue(id, out var type) || type.Rule == NetworkRule.HostOnly)
            Report($"Message {id} is not known, or only the host can send it", player);
          else if (FindPlayer(target) is { } receiver)
            SendMessage(player, receiver, id, reader.Rest, delivery);
        }
        else if (RaiseMessage(player, id, packet.AsMemory(packet.Length - reader.Rest.Length)) && kind == PacketKind.ToEveryone)
          SendMessage(player, null, id, reader.Rest, delivery);
        return true;

      default:
        return false;
    }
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
    {
      Send(receiver.Connection, packet, delivery);
      return;
    }
    foreach (var client in _clients.Values)
      if (client != sender)
        Send(client.Connection, packet, delivery);
  }

  /// <summary>
  /// Tells every client about a change
  /// </summary>
  private void TellClients(ReadOnlySpan<byte> packet)
  {
    foreach (var connection in _clients.Keys)
      Send(connection, packet, Delivery.Reliable);
  }

  /// <summary>
  /// Tells every client except the player itself if a player is ready
  /// </summary>
  private void TellReady(NetworkPlayer player)
  {
    var packet = _writer.Start(PacketKind.PlayerReady).Number(player.Id).Byte(player.IsReady ? (byte)1 : (byte)0).Packet;
    foreach (var client in _clients.Values)
      if (client != player)
        Send(client.Connection, packet, Delivery.Reliable);
  }

  /// <summary>
  /// Takes a player out of the session and tells the others. Does nothing if they are already out
  /// </summary>
  private void RemoveClient(NetworkPlayer player, SessionReason reason)
  {
    if (!_clients.Remove(player.Connection))
      return;
    _stuck.Remove(player.Connection);
    _players = _players.Where(x => x != player).ToArray();
    Raise(new PlayerLeftEvent(player, reason));
    TellClients(_writer.Start(PacketKind.PlayerLeft).Number(player.Id).Byte((byte)reason).Packet);
  }

  /// <summary>
  /// Does not let a connection in
  /// </summary>
  /// <returns>Will return true, the packet itself was fine</returns>
  private bool Refuse(int connection, SessionReason reason)
  {
    _pending.Remove(connection);
    SayGoodbye(connection, reason);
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
      _nextId = _nextId == ushort.MaxValue ? 1 : _nextId + 1;
    } while (FindPlayer(id) != null);
    return id;
  }
}
