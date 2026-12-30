using BlueJay.Networking.Events;

namespace BlueJay.Networking.Internal;

/// <content>
/// What only a client does: everything goes to the host, and comes from the host
/// </content>
internal sealed partial class NetworkSession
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
  /// Until when the host has to be able to take packets again, when it is in <see cref="_stuck"/>
  /// </summary>
  private long _stuckDeadline;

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
    if (State == NetworkState.ChangingHost)
    {
      Send(connection, Rejoin(), Delivery.Reliable);
      return;
    }

    _joinDeadline = After(WelcomeTimeout);
    var hello = _writer.Start(PacketKind.Hello).Bytes(Marker).Byte(ProtocolVersion)
      .Text(_options.GameId).Text(_options.GameVersion).Text(_playerName);
    Send(connection, hello.Packet, Delivery.Reliable);
  }

  /// <summary>
  /// The connection to the host is gone
  /// </summary>
  private void OnHostDisconnected(int connection, SessionReason reason)
  {
    if (connection != _hostConnection)
      return;

    if (_isMoving)
      Move(); // Not the end yet, the next host may not be ready
    else if (State != NetworkState.Joining && _nextHost != null
      && reason is SessionReason.TimedOut or SessionReason.Left or SessionReason.HostLeft)
      ChangeHost(reason == SessionReason.TimedOut ? reason : SessionReason.HostLeft);
    else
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
      var goodbye = reader.Reason();
      if (goodbye == SessionReason.HostLeft && _nextHost != null && !_isMoving)
      {
        Close(_hostConnection, SessionReason.Left);
        ChangeHost(goodbye);
      }
      else
        End(_isMoving ? SessionReason.HostLeft : goodbye); // The next host does not know us
      return true;
    }

    // An unreliable message can overtake the welcome
    if (State == NetworkState.Joining || _isMoving)
      return delivery == Delivery.Unreliable || (kind == PacketKind.Welcome && OnWelcome(ref reader));

    switch (kind)
    {
      case PacketKind.PlayerJoined:
        var joined = new NetworkPlayer(reader.Number(), CleanName(reader.Text()), false, false);
        if (!reader.IsComplete || FindPlayer(joined.Id) != null || _players.Length >= _hostOptions.MaxPlayers)
          return false;
        _players = [.. _players, joined];
        _nextId = IdAfter(joined.Id);
        Raise(new PlayerJoinedEvent(joined));
        return true;

      case PacketKind.PlayerLeft:
        var left = FindPlayer(reader.Number());
        var reason = reader.Reason();
        if (!reader.IsComplete || left == null || left.IsHost || left.IsLocal)
          return false;
        _players = _players.Where(x => x != left).ToArray();
        _tokens.Remove(left.Id);
        if (_nextHost == left)
          _nextHost = null; // The host says who it is now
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

      case PacketKind.Joinable:
        IsJoinable = reader.Byte() == 1;
        return reader.IsComplete;

      case PacketKind.NextHost:
        _nextHost = FindPlayer(reader.Number());
        _nextAddress = reader.Text();
        return reader.IsComplete && _nextHost is { IsHost: false };

      case PacketKind.Token:
        var owner = reader.Number();
        _tokens[owner] = reader.Bytes(TokenSize).ToArray();
        return reader.IsComplete && FindPlayer(owner) != null;

      case PacketKind.HostLeaving:
        if (!reader.IsComplete || _nextHost == null || State != NetworkState.Joined)
          return false;
        State = NetworkState.ChangingHost;
        _moveDeadline = After(MoveTimeout);
        _link!.Send(_hostConnection, _writer.Start(PacketKind.Settled).Packet, Delivery.Reliable);
        return true;

      case PacketKind.Request:
        var asked = (Sender: reader.Number(), Id: (ushort)reader.Number());
        if (reader.IsBroken || !IsAllowed(reader.Rest.Length, delivery) || _nextHost != LocalPlayer || State != NetworkState.ChangingHost)
          return false;
        return TakeRequest(asked.Sender, asked.Id, packet.AsMemory(packet.Length - reader.Rest.Length));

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
  /// The host let us in, or a new host let us back in
  /// </summary>
  private bool OnWelcome(ref PacketReader reader)
  {
    var localId = reader.Number();
    var hostId = reader.Number();
    var nextId = reader.Number();
    var token = reader.Bytes(TokenSize).ToArray();
    var maxPlayers = Math.Clamp(reader.Number(), 1, NetworkLimits.MaxPlayers);
    var joinable = reader.Byte() == 1;
    var name = CleanText(reader.Text(), MaxTextLength);
    var count = reader.Number();
    // The host cannot name more players than the session holds, so a bad one cannot fill this computer's memory
    if (reader.IsBroken || count > maxPlayers)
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
    if (_isMoving && (localId != LocalPlayer.Id || hostId != _nextHost?.Id))
      return false;

    _token = token;
    _nextId = nextId;
    IsJoinable = joinable;
    _hostOptions = new HostOptions { Name = name, MaxPlayers = maxPlayers };
    if (_isMoving)
      OnMoved(players);
    else
    {
      SetPlayers(players);
      State = NetworkState.Joined;
      Raise(new PeerStartedEvent(LocalPlayer));
    }
    return true;
  }

  /// <summary>
  /// Sends a message to the host, who passes it on when it is not only for them. Keeps it when there is no host to send it to
  /// </summary>
  /// <param name="receiver">Who it is for</param>
  /// <param name="player">The player it is for, for <see cref="MessageReceiver.Player"/></param>
  /// <param name="id">The id of its type</param>
  /// <param name="data">What the type wrote</param>
  /// <param name="delivery">How it travels</param>
  private void SendMessageToHost(
    MessageReceiver receiver, NetworkPlayer? player, ushort id, ReadOnlySpan<byte> data, Delivery delivery)
  {
    var packet = receiver switch
    {
      MessageReceiver.Everyone => StartMessage(PacketKind.ToEveryone, delivery),
      MessageReceiver.Host => StartMessage(PacketKind.ToHost, delivery),
      _ => StartMessage(PacketKind.ToPlayer, delivery).Number(player!.Id)
    };
    var sent = State == NetworkState.Joined && Send(_hostConnection, packet.Number(id).Bytes(data).Packet, delivery);
    // Checked before adding, so a message of any size fits when there is room. Bounds what piles up while the host changes
    if (!sent && delivery == Delivery.Reliable && _heldBytes < _options.MaxWaitingBytes)
    {
      _held.Add(new HeldMessage(receiver, player, id, data.ToArray()));
      _heldBytes += data.Length + RequestOverhead;
    }
  }
}
