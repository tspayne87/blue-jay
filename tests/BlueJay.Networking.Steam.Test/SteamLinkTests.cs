using BlueJay.Networking.Connectors;
using BlueJay.Networking.Steam.Internal;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Tests for what only the Steam connector has to deal with. The rules of a session run over it in the core's tests
/// </summary>
public class SteamLinkTests
{
  /// <summary>
  /// One player's connector, and what its links report in order
  /// </summary>
  private sealed class Player : INetworkLinkEvents
  {
    public readonly FakeSteamUser User;
    public readonly SteamConnector Connector;
    public readonly List<object> Reports = new();
    public INetworkLink Link = null!;
    public bool HasSpace = true;

    public Player(FakeSteamServers servers, string version = "1")
    {
      User = servers.Add();
      Connector = new SteamConnector(User.Session, User, User, new NetworkOptions { GameId = "game", GameVersion = version }, servers);
    }

    public ulong Id => User.Client.UserId;
    public string Address => (string)Reports[0];
    public ulong Lobby => ulong.Parse(Address);
    public void Host(HostOptions? options = null) => Link = Connector.Host(options ?? new HostOptions { Name = "Room" }, this)!;
    public void Join(string address) => Link = Connector.Join(address, this)!;

    public void Started(string address) => Reports.Add(address);
    public void Failed(SessionReason reason) => Reports.Add($"failed {reason}");
    public void Connected(int connection) => Reports.Add(connection);
    public void Received(int connection, ReadOnlySpan<byte> data) => Reports.Add(data.ToArray());
    public bool HasRoom(int connection) => HasSpace;
    public void Disconnected(int connection, SessionReason reason) => Reports.Add(reason);
    public void Error(Exception exception) => Reports.Add(exception);
  }

  private readonly FakeSteamServers _servers = new();

  private void Run(int steps, params Player[] players)
  {
    for (var i = 0; i < steps; ++i)
    {
      _servers.Step();
      foreach (var player in players)
        player.Link.Update();
    }
  }

  private Player NewHost(HostOptions? options = null)
  {
    var host = new Player(_servers);
    host.Host(options);
    Run(2, host);
    Assert.Single(host.Reports);
    return host;
  }

  private Player NewClient(Player host, params Player[] others)
  {
    var client = new Player(_servers);
    client.Join(host.Address);
    Run(8, [host, client, .. others]);
    Assert.Equal([1], client.Reports);
    return client;
  }

  [Theory]
  [InlineData(SessionVisibility.Friends, 4, 4)]
  [InlineData(SessionVisibility.Public, 256, 250)] // The most Steam has room for
  public void HostingMakesALobby(SessionVisibility visibility, int players, int members)
  {
    var host = new Player(_servers);
    host.Host(new HostOptions { Name = "Room", MaxPlayers = players, Visibility = visibility });
    host.Link.Update();
    Assert.Empty(host.Reports);
    Run(2, host);
    var lobby = _servers.Lobbies[host.Lobby];
    Assert.Equal((visibility, members, "Room", host.Id), (lobby.Visibility, lobby.MaxMembers, lobby.Name, lobby.Host));

    host.Link.Dispose();
    Assert.Empty(_servers.Lobbies);
    Assert.Null(host.User.Listener);
  }

  [Fact]
  public void HostingCanFail()
  {
    var noLobby = new Player(_servers);
    noLobby.User.CannotCreate = true;
    var noSocket = new Player(_servers);
    noSocket.User.CannotListen = true;
    var broken = new Player(_servers);
    broken.User.LobbyError = new InvalidOperationException("Steam");
    foreach (var player in new[] { noLobby, noSocket, broken })
      player.Host();
    Run(3, noLobby, noSocket, broken);
    Assert.Equal(["failed Unavailable"], noLobby.Reports);
    Assert.Equal(["failed Unavailable"], noSocket.Reports);
    Assert.Equal([broken.User.LobbyError, "failed Unavailable"], broken.Reports);
    noSocket.Link.Dispose();
    Assert.Empty(_servers.Lobbies);
  }

  [Theory]
  [InlineData(SessionReason.Full)]
  [InlineData(SessionReason.NotAllowed)]
  [InlineData(SessionReason.NotFound)]
  public void JoiningTellsWhySteamRefused(SessionReason reason)
  {
    var player = new Player(_servers);
    player.User.Refuse = reason;
    player.Join("5");
    Run(3, player);
    Assert.Equal([$"failed {reason}"], player.Reports);
    player.Link.Dispose();
  }

  [Fact]
  public void ALobbyThatBreaksIsAnError()
  {
    var player = new Player(_servers);
    player.User.LobbyError = new InvalidOperationException("Steam");
    player.Join("5");
    Run(3, player);
    Assert.Equal([player.User.LobbyError, "failed Error"], player.Reports);
  }

  [Fact]
  public void ALobbyWithoutAHostIsNotFound()
  {
    var host = NewHost();
    var player = new Player(_servers);
    player.Join(host.Address);
    Run(1, host);
    host.Link.Dispose(); // They are the only one now
    Run(4, player);
    Assert.Equal(["failed NotFound"], player.Reports);

    // With others in it who never say who hosts, it takes a while
    var lobby = NewHost();
    _servers.Lobbies[lobby.Lobby].Host = 0;
    var other = new Player(_servers);
    other.Join(lobby.Address);
    Run(20, other);
    Assert.Empty(other.Reports);
    Run(20, other);
    Assert.Equal(["failed NotFound"], other.Reports);
  }

  [Fact]
  public void LeavingWhileSteamIsBusyLeavesTheLobbyLater()
  {
    var host = new Player(_servers);
    host.Host();
    host.Link.Dispose();
    _servers.Step();
    Assert.Single(_servers.Lobbies);
    host.User.Session.Update(null);
    Assert.Empty(_servers.Lobbies);
    Assert.Empty(host.Reports);

    var other = NewHost();
    var player = new Player(_servers);
    player.Join(other.Address);
    player.Link.Dispose();
    _servers.Step();
    player.User.Session.Update(null);
    Assert.Equal([other.Id], _servers.Lobbies[other.Lobby].Members);
  }

  [Fact]
  public void JoiningAgainRightAwayStaysInTheLobby()
  {
    var host = NewHost();
    var player = new Player(_servers);
    player.Join(host.Address);
    player.Link.Dispose();
    player.Join(host.Address); // The first answer comes while this one waits
    Run(8, host, player);
    Assert.Equal([1], player.Reports);
    Assert.Equal(2, _servers.Lobbies[host.Lobby].Members.Count);
    player.Link.Dispose();
    Assert.Single(_servers.Lobbies[host.Lobby].Members);
  }

  [Fact]
  public void OnlyPlayersInTheLobbyCanConnect()
  {
    var host = NewHost();
    var stranger = new Player(_servers);
    var ended = new Ended();
    var connection = stranger.User.Connect(host.Id, ended);
    Run(5, host);
    stranger.User.Client.RunCallbacks();
    Assert.Null(ended.Reason); // They may still show up
    Run(8, host);
    stranger.User.Client.RunCallbacks();
    Assert.Equal(1100 + (int)SessionReason.NotAllowed, ended.Reason);
    stranger.User.Close(connection, 0);

    // Steam told the host about the connection first
    stranger.User.Connect(host.Id, ended);
    Run(2, host);
    Assert.Single(host.Reports);
    _servers.Lobbies[host.Lobby].Members.Add(stranger.Id);
    Run(3, host);
    Assert.Equal([host.Address, 1], host.Reports);
    host.Link.Dispose();
  }

  private sealed class Ended : ISteamSocketEvents
  {
    public int? Reason;
    public void OnConnecting(uint connection, ulong user) { }
    public void OnConnected(uint connection) { }
    public void OnEnded(uint connection, bool byOther, int reason) => Reason = reason;
    public void OnReceived(uint connection, ReadOnlySpan<byte> data) { }
  }

  [Fact]
  public void BothSidesSendAndTheLastMessagesComeBeforeTheEnd()
  {
    var host = NewHost();
    var client = NewClient(host);
    Assert.True(host.Link.Send(1, [1, 2], Delivery.Reliable));
    Assert.True(client.Link.Send(1, [3], Delivery.Unreliable));
    Run(1, host, client);
    Assert.Equal(new byte[] { 1, 2 }, client.Reports[^1]);
    Assert.Equal(new byte[] { 3 }, host.Reports[^1]);
    Assert.Equal(25, host.Link.GetPing(1));
    Assert.Null(host.Link.GetPing(2));
    Assert.False(host.Link.Send(2, [1], Delivery.Reliable));

    // Nothing is read before Steam also says that it is over
    client.Reports.Clear();
    host.Link.Send(1, [4], Delivery.Reliable);
    host.Link.Send(1, [5], Delivery.Reliable);
    _servers.Step();
    host.Link.Disconnect(1, SessionReason.Kicked);
    Run(3, host, client);
    Assert.Equal([4, 5], client.Reports.OfType<byte[]>().Select(x => x[0]));
    Assert.Equal(SessionReason.Kicked, client.Reports[^1]);
    Assert.Equal(3, client.Reports.Count);
    Assert.Empty(client.User.Open);
    Assert.DoesNotContain(host.Reports, x => x is SessionReason); // It closed the connection itself
    Assert.False(client.Link.Send(1, [1], Delivery.Reliable));
  }

  [Fact]
  public void WhatHasNoRoomStaysWithSteam()
  {
    var host = NewHost();
    var client = NewClient(host);
    client.Reports.Clear();
    client.HasSpace = false;
    host.Link.Send(1, [1], Delivery.Reliable);
    Run(1, host, client);
    host.Link.Disconnect(1, SessionReason.Left);
    Run(3, host, client);
    Assert.Empty(client.Reports);
    client.HasSpace = true;
    Run(1, client);
    Assert.Equal([new byte[] { 1 }, SessionReason.Left], client.Reports);
  }

  [Fact]
  public void ALostConnectionTimesOut()
  {
    var host = NewHost();
    var client = NewClient(host);
    client.User.CutOff();
    Run(1, host, client);
    Assert.Equal(SessionReason.TimedOut, host.Reports[^1]);
    Assert.Equal(SessionReason.TimedOut, client.Reports[^1]);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)] // A player who does not host yet does not even notice who connects
  public void TheLobbyGoesToTheNextHost(bool turnsAway)
  {
    _servers.TurnsAway = turnsAway;
    var host = NewHost();
    var ann = NewClient(host);
    var bob = NewClient(host, ann);
    Assert.Equal(ann.Id.ToString(), host.Link.GetAddress(1));
    var next = host.Link.GetAddress(1)!;
    host.Link.Dispose();
    Run(2, ann, bob);
    Assert.Equal([1, SessionReason.Left], bob.Reports);
    var lobby = _servers.Lobbies[host.Lobby];
    Assert.Equal(bob.Id, lobby.Owner);

    // Bob is faster
    Assert.Equal(host.Address, bob.Link.MoveTo(next));
    Run(5, ann, bob);
    ann.Reports.Clear();
    ann.Link.TakeOver(new HostOptions());
    ann.Link.SetJoinable(false);
    Assert.Equal([host.Address], ann.Reports);
    Run(16, ann, bob);
    Assert.Equal([1, SessionReason.Left, 2], bob.Reports);
    Assert.Equal(ann.Id, lobby.Owner);
    Assert.False(lobby.Joinable);
    Assert.Equal(["joinable False"], ann.User.Log); // Once, and not before she could
    ann.Link.SetJoinable(true);
    Run(1, ann, bob);
    Assert.True(lobby.Joinable);

    var cat = NewClient(ann, bob);
    Assert.Equal(cat.Id.ToString(), ann.Link.GetAddress(3));
  }

  [Fact]
  public void ANewPlayerWaitsUntilTheNewHostHasTheLobby()
  {
    var host = NewHost();
    var ann = NewClient(host);
    host.User.IsCutOff = true; // Steam did not notice yet
    ann.Link.TakeOver(new HostOptions());
    var bob = new Player(_servers);
    bob.Join(host.Address);
    Run(6, ann, bob);
    Assert.Empty(bob.Reports);
    host.User.CutOff();
    Assert.Equal(bob.Id, _servers.Lobbies[host.Lobby].Owner); // Who does not know who hosts, so he passes it on
    Run(12, ann, bob);
    Assert.Equal([1], bob.Reports);
    Assert.Equal((ann.Id, ann.Id), (_servers.Lobbies[host.Lobby].Owner, _servers.Lobbies[host.Lobby].Host));
  }

  [Fact]
  public void AHostWhoLeavesGivesTheLobbyToTheNextOne()
  {
    var host = NewHost();
    var ann = NewClient(host);
    var eve = NewClient(host, ann); // Steam would pick her
    var lobby = _servers.Lobbies[host.Lobby];
    host.Link.HandOver(1);
    Run(6, host, ann, eve);
    Assert.Equal((ann.Id, 0ul), (lobby.Owner, lobby.Host)); // Ann does not give it back
    host.Link.Dispose();
    Run(1, ann, eve);
    Assert.Equal(ann.Id, lobby.Owner);

    var bob = new Player(_servers);
    bob.Join(host.Address);
    Run(3, ann, bob);
    ann.Link.TakeOver(new HostOptions());
    Run(6, ann, bob);
    Assert.Equal((ann.Id, ann.Id), (lobby.Owner, lobby.Host));
    Assert.Equal([1], bob.Reports);
  }

  [Fact]
  public void AMemberCannotPretendToHost()
  {
    var host = NewHost();
    var eve = NewClient(host);
    eve.Link.TakeOver(new HostOptions()); // While the host is still there
    Run(3, host, eve);
    var bob = NewClient(host, eve);
    bob.Link.Send(1, [1], Delivery.Reliable);
    Run(2, host, eve, bob);
    Assert.Equal([1], Assert.IsType<byte[]>(host.Reports[^1]));
    Assert.Equal(host.Id, _servers.Lobbies[host.Lobby].Host);
  }

  [Fact]
  public void ANewPlayerFollowsAChangeOfHostWhileJoining()
  {
    _servers.TurnsAway = false;
    var host = NewHost();
    var ann = NewClient(host);
    host.User.IsCutOff = true;
    var bob = new Player(_servers);
    bob.Join(host.Address);
    Run(5, ann, bob);
    Assert.Empty(bob.Reports); // Still trying the one who is gone
    host.User.CutOff();
    Run(1, ann, bob);
    ann.Link.TakeOver(new HostOptions());
    Run(5, ann, bob);
    Assert.Equal([1], bob.Reports);
  }

  [Fact]
  public void WhenSteamClosesEverythingEnds()
  {
    var host = NewHost();
    var client = NewClient(host);
    var busy = new Player(_servers);
    busy.Host();
    foreach (var player in new[] { host, client, busy })
    {
      player.Reports.Clear();
      player.User.Client.Waiting.Enqueue(x => x.RaiseClosed());
      player.Link.Update();
      Assert.Equal(["failed Unavailable"], player.Reports);

      // The fake checks that Steam is not used anymore
      Assert.False(player.Link.Send(1, [1], Delivery.Reliable));
      Assert.Null(player.Link.GetPing(1));
      player.Link.SetJoinable(false);
      player.Link.Update();
      player.Link.Disconnect(1, SessionReason.Left);
      player.Link.Dispose();
      Assert.False(player.Connector.IsAvailable);
      Assert.Null(player.Connector.Host(new HostOptions(), player));
      Assert.Null(player.Connector.Join("5", player));
      Assert.False(player.Connector.OpenInvite("5"));
      Assert.Null(player.Connector.LaunchAddress);
    }
  }

  [Fact]
  public void CallbacksRunOnceAFrame()
  {
    var host = NewHost();
    var runs = host.User.Client.Runs;
    for (var i = 0; i < 3; ++i)
    {
      host.User.Session.Update(null); // What SteamSystem does
      host.Link.Update();
    }
    Assert.Equal(runs + 3, host.User.Client.Runs);
    host.Link.Update();
    Assert.Equal(runs + 4, host.User.Client.Runs);
  }

  [Fact]
  public void SearchingFindsPublicSessionsOfThisGame()
  {
    NewHost(new HostOptions { Name = "Friends" });
    NewHost(new HostOptions { Name = "Private", Visibility = SessionVisibility.Private });
    var open = NewHost(new HostOptions { Name = "Open", Visibility = SessionVisibility.Public });
    var older = new Player(_servers, "0");
    older.Host(new HostOptions { Name = "Older", Visibility = SessionVisibility.Public });
    Run(2, older);

    var player = new Player(_servers);
    var answers = new List<IReadOnlyList<FoundSession>>();
    void Search()
    {
      player.Connector.Search(answers.Add);
      _servers.Step();
      player.User.Session.Update(null);
    }
    Search();
    Assert.Equal([new FoundSession(new NetworkAddress("steam", open.Address), "Open", 1, 4)], Assert.Single(answers));

    // Not when it is closed for others, or the search does not work
    open.Link.SetJoinable(false);
    open.Link.Update();
    Search();
    Assert.Empty(answers[1]);
    open.Link.SetJoinable(true);
    open.Link.Update();
    player.User.LobbyError = new InvalidOperationException("Steam");
    Search();
    Assert.Empty(answers[2]);

    // Always one answer, also when Steam closes before it comes
    player.Connector.Search(answers.Add);
    player.User.Client.Waiting.Enqueue(x => x.RaiseClosed());
    player.User.Session.Update(null);
    Assert.Empty(answers[3]);
    _servers.Step();
    player.User.Session.Update(null);
    Assert.Equal(4, answers.Count);
  }

  [Fact]
  public void InvitesComeFromSteam()
  {
    var player = new Player(_servers);
    Assert.Null(player.Connector.TakeAccepted());
    player.User.Client.RaiseLobby(7);
    player.User.Client.RaiseLobby(8);
    Assert.Equal("8", player.Connector.TakeAccepted());
    Assert.Null(player.Connector.TakeAccepted());

    Assert.True(player.Connector.OpenInvite("9"));
    Assert.False(player.Connector.OpenInvite("nonsense"));
    Assert.Equal(["invite 9"], player.User.Log);
  }

  [Theory]
  [InlineData("+connect_lobby 109775241", "109775241")]
  [InlineData("-windowed +connect_lobby  12 -x", "12")]
  [InlineData("+connect_lobby", null)]
  [InlineData("+connect_lobby 0", null)]
  [InlineData("+connect_lobby 99999999999999999999999", null)]
  [InlineData("x+connect_lobby 5", null)]
  [InlineData(" ", null)]
  public void AnInviteCanStartTheGame(string arguments, string? address)
  {
    var player = new Player(_servers);
    player.User.LaunchArguments = arguments;
    Assert.Equal(address, player.Connector.LaunchAddress);
  }

  [Fact]
  public void OnlyLobbiesAreAddresses()
  {
    var player = new Player(_servers);
    foreach (var address in new[] { "", "0", "-5", " 5", "5.5", "192.168.1.5:80", "99999999999999999999999" })
      Assert.Null(player.Connector.Join(address, player));
    player.User.Client.RaiseConnection(false); // Steam is there but offline
    Assert.False(player.Connector.IsAvailable);
  }
}
