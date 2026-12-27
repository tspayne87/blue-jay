using BlueJay.Networking.Events;
using BlueJay.Networking.Internal;

namespace BlueJay.Networking;

/// <content>
/// What only a client does: everything goes to the host, and comes from the host
/// </content>
public sealed partial class NetworkPeer
{
  /// <summary>
  /// The connection to the host, 0 before it is there
  /// </summary>
  private int _hostConnection;

  /// <summary>
  /// Until when joining may take
  /// </summary>
  private long _joinDeadline;

  /// <summary>
  /// The host can be reached. The client speaks first
  /// </summary>
  private void OnHostConnected(int connection)
  {
    if (_hostConnection != 0)
    {
      Close(connection, SessionReason.Error);
      return;
    }

    _hostConnection = connection;
    _inbox!.Trust(connection);
    _joinDeadline = After(WelcomeTimeout);
    var hello = _writer.Start(PacketKind.Hello).Bytes(Marker).Byte(ProtocolVersion)
      .Text(_options.GameId).Text(_options.GameVersion).Text(PlayerName);
    SendToHost(hello.Packet, Delivery.Reliable);
  }

  /// <summary>
  /// The connection to the host is gone
  /// </summary>
  private void OnHostDisconnected(int connection, SessionReason reason)
  {
    if (connection == _hostConnection)
      End(reason == SessionReason.Left ? SessionReason.HostLeft : reason);
  }

  /// <summary>
  /// The host sent something
  /// </summary>
  /// <param name="kind">What it is</param>
  /// <param name="delivery">How it was sent</param>
  /// <param name="packet">The whole packet</param>
  /// <returns>Will return false if the packet makes no sense</returns>
  private bool OnHostPacket(PacketKind kind, Delivery delivery, byte[] packet)
  {
    var reader = new PacketReader(packet.AsSpan(1));
    if (kind == PacketKind.Goodbye)
    {
      End(reader.Reason());
      return true;
    }

    // An unreliable message can overtake the welcome
    if (State == NetworkState.Joining)
      return delivery == Delivery.Unreliable || (kind == PacketKind.Welcome && OnWelcome(ref reader));

    switch (kind)
    {
      case PacketKind.PlayerJoined:
        var joined = new NetworkPlayer(reader.Number(), CleanName(reader.Text()), false, false);
        if (!reader.IsComplete || FindPlayer(joined.Id) != null || _players.Length >= NetworkLimits.MaxPlayers)
          return false;
        _players = [.. _players, joined];
        Raise(new PlayerJoinedEvent(joined));
        return true;

      case PacketKind.PlayerLeft:
        var left = FindPlayer(reader.Number());
        var reason = reader.Reason();
        if (!reader.IsComplete || left == null || left.IsHost || left.IsLocal)
          return false;
        _players = _players.Where(x => x != left).ToArray();
        Raise(new PlayerLeftEvent(left, reason));
        return true;

      case PacketKind.PlayerReady:
        var changed = FindPlayer(reader.Number());
        var ready = reader.Byte();
        if (!reader.IsComplete || ready > 1 || changed == null || changed.IsLocal)
          return false;
        changed.IsReady = ready == 1;
        Raise(new PlayerChangedEvent(changed));
        return true;

      case PacketKind.Message:
        var sender = FindPlayer(reader.Number());
        var id = (ushort)reader.Number();
        if (reader.IsBroken || !IsAllowed(reader.Rest.Length, delivery) || sender is { IsLocal: true })
          return false;
        // Only an unreliable message can come before its sender joined, or after they left
        if (sender == null)
          return delivery == Delivery.Unreliable;
        RaiseMessage(sender, id, packet.AsMemory(packet.Length - reader.Rest.Length));
        return true;

      default:
        return false;
    }
  }

  /// <summary>
  /// The host let us in
  /// </summary>
  private bool OnWelcome(ref PacketReader reader)
  {
    var localId = reader.Number();
    var hostId = reader.Number();
    var count = reader.Number();
    if (reader.IsBroken || count > NetworkLimits.MaxPlayers)
      return false;

    var players = new NetworkPlayer[count];
    for (var i = 0; i < count; ++i)
    {
      var id = reader.Number();
      var ready = reader.Byte() == 1;
      players[i] = new NetworkPlayer(id, CleanName(reader.Text()), id == hostId, id == localId) { IsReady = ready };
    }
    if (!reader.IsComplete || localId == hostId || players.DistinctBy(x => x.Id).Count() != count
      || !players.Any(x => x.IsHost) || !players.Any(x => x.IsLocal))
      return false;

    _players = players;
    LocalPlayer = players.First(x => x.IsLocal);
    HostPlayer = players.First(x => x.IsHost);
    State = NetworkState.Joined;
    Raise(new PeerStartedEvent(LocalPlayer));
    return true;
  }

  /// <summary>
  /// Sends a message to the host, who passes it on when it is not only for them
  /// </summary>
  /// <param name="receiver">Who it is for, null for everyone</param>
  /// <param name="id">The id of its type</param>
  /// <param name="data">What the type wrote</param>
  /// <param name="delivery">How it travels</param>
  private void SendMessageToHost(NetworkPlayer? receiver, ushort id, ReadOnlySpan<byte> data, Delivery delivery)
  {
    var packet = receiver switch
    {
      null => StartMessage(PacketKind.ToEveryone, delivery),
      { IsHost: true } => StartMessage(PacketKind.ToHost, delivery),
      _ => StartMessage(PacketKind.ToPlayer, delivery).Number(receiver.Id)
    };
    SendToHost(packet.Number(id).Bytes(data).Packet, delivery);
  }

  /// <summary>
  /// Sends a packet to the host
  /// </summary>
  private void SendToHost(ReadOnlySpan<byte> packet, Delivery delivery) => Send(_hostConnection, packet, delivery);
}
