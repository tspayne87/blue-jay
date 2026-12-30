using BlueJay.Networking.Connectors;
using BlueJay.Networking.Steam.Internal;
using BlueJay.Networking.Steam.Test;

namespace BlueJay.Networking.Test;

/// <summary>
/// The Steam connector on a fake Steam, in the place of the core's network in memory
/// </summary>
internal sealed class TestNetwork : IDisposable
{
  public const int Timings = 100;
  public readonly bool IsBad = false;
  public readonly FakeSteamServers Steam = new() { LobbiesHaveLimits = false };

  /// <summary>
  /// If what a player sent waits outside when there is no room, instead of ending the connection
  /// </summary>
  public readonly bool KeepsWhatHasNoRoom = true;

  /// <summary>
  /// The hosts by the name others join them with, and the lobbies behind the names
  /// </summary>
  public readonly Dictionary<string, TestLink> Hosts = new();
  public readonly Dictionary<string, string> Lobbies = new();
  public readonly List<TestLink> Links = new();

  /// <summary>
  /// Delivers what was sent. Connecting takes Steam several rounds, which are all done here, as in memory it takes one
  /// </summary>
  public bool Step()
  {
    Round();
    for (var i = 0; i < 20 && Links.Any(x => x.IsConnecting); ++i)
      Round();
    return true;
  }

  private void Round()
  {
    Steam.Step();
    foreach (var link in Links.ToArray())
      link.Pump();
  }

  public void Dispose()
  {
    foreach (var link in Links)
      link.Dispose();
  }
}

/// <summary>
/// The real connector of one player, using names for addresses like the one in memory
/// </summary>
internal sealed class TestConnector : INetworkConnector
{
  private readonly TestNetwork _network;
  private readonly FakeSteamUser _user;
  private readonly SteamConnector _connector;
  public string Name { get; }
  public bool IsAvailable { get; set; } = true;
  public TestLink? Last;

  public TestConnector(TestNetwork network, string name = "memory")
  {
    (_network, Name) = (network, name);
    _user = network.Steam.Add();
    _connector = new SteamConnector(_user.Session, _user, _user, new NetworkOptions { GameId = "test" }, network.Steam);
  }

  public INetworkLink? Host(HostOptions options, INetworkLinkEvents events)
  {
    Last = new TestLink(_network, _user, events, options.Name);
    if (_network.Hosts.ContainsKey(options.Name))
      events.Failed(SessionReason.Error);
    else
      Last.Open(x => _connector.Host(options, x));
    return Last;
  }

  public INetworkLink? Join(string address, INetworkLinkEvents events)
  {
    if (_connector.Join("nonsense", events) != null || address == "nonsense")
      return null;
    Last = new TestLink(_network, _user, events, string.Empty);
    if (address != "silent")
      Last.Open(x => _connector.Join(_network.Lobbies.GetValueOrDefault(address, "999"), x));
    return Last;
  }
}

/// <summary>
/// One side of a connection
/// </summary>
internal sealed class TestEnd
{
  public bool Open = true;
}

/// <summary>
/// The connections of one session
/// </summary>
internal sealed class TestLink : INetworkLink, INetworkLinkEvents
{
  private readonly TestNetwork _network;
  private readonly FakeSteamUser _user;
  private INetworkLink? _link;
  private string _name;
  private bool _isOpening;
  private string? _movingTo;

  public readonly INetworkLinkEvents Events;
  public readonly Dictionary<int, TestEnd> Ends = new();
  public readonly HashSet<int> Full = new();
  public bool? Joinable;
  public bool Disposed;
  public bool CanHost = true;
  public int Attempts => _user.Connects;

  public TestLink(TestNetwork network, FakeSteamUser user, INetworkLinkEvents events, string name)
  {
    (_network, _user, Events, _name) = (network, user, events, name);
    network.Links.Add(this);
  }

  public void Open(Func<INetworkLinkEvents, INetworkLink?> open)
  {
    _isOpening = true;
    _link = open(this);
    Assert.NotNull(_link);
  }

  /// <summary>
  /// If a connection is about to be made
  /// </summary>
  public bool IsConnecting => !Disposed && !IsCutOff && (_isOpening || _movingTo is { } name && _network.Hosts.TryGetValue(name, out var host) && !host.IsCutOff);

  public bool IsCutOff
  {
    get => _user.IsCutOff;
    set => _user.IsCutOff = value;
  }

  public void Pump()
  {
    if (!Disposed)
      _link?.Update();
  }

  public void Update()
  {
    Assert.False(Disposed);
    _link?.Update();
  }

  public bool Send(int connection, ReadOnlySpan<byte> data, Delivery delivery)
  {
    Assert.False(Disposed);
    if (_isOpening)
      _network.Step(); // Only tests that send by themselves have to wait
    return !Full.Contains(connection) && _link!.Send(connection, data, delivery);
  }

  public void Disconnect(int connection, SessionReason reason)
  {
    if (!Ends.TryGetValue(connection, out var end))
      return;
    end.Open = false;
    _link!.Disconnect(connection, reason);
  }

  public void SetJoinable(bool joinable) => _link!.SetJoinable((Joinable = joinable).Value);
  public int? GetPing(int connection) => Ends.ContainsKey(connection) ? 40 + connection : null; // The real one is tested on its own

  public string? GetAddress(int connection)
  {
    if (!CanHost || _link!.GetAddress(connection) is not { } address)
      return null;
    var other = _network.Links.Last(x => x._user.Client.UserId.ToString() == address);
    return other.CanHost ? other.LinkName : null;
  }

  private string LinkName => $"link {_network.Links.IndexOf(this)}";

  public string GetSource(int connection) => _link!.GetSource(connection);

  public void HandOver(int connection) => _link!.HandOver(connection);

  public string MoveTo(string address)
  {
    Assert.DoesNotContain(Ends.Values, x => x.Open);
    _movingTo = address;
    var lobby = _link!.MoveTo(_network.Links.Single(x => x.LinkName == address)._user.Client.UserId.ToString());
    _network.Lobbies[address] = lobby;
    return address;
  }

  public void TakeOver(HostOptions options)
  {
    Assert.DoesNotContain(Ends.Values, x => x.Open);
    _name = LinkName;
    if (CanHost)
      _link!.TakeOver(options);
    else
      Events.Failed(SessionReason.Error);
  }

  public void CutOff()
  {
    _user.CutOff();
    foreach (var link in _network.Links)
      link.Pump();
  }

  public void Lose(SessionReason reason)
  {
    Assert.Equal(SessionReason.TimedOut, reason);
    CutOff();
  }

  public void Dispose()
  {
    if (Disposed)
      return;
    Disposed = true;
    foreach (var end in Ends.Values)
      end.Open = false;
    foreach (var name in _network.Hosts.Where(x => x.Value == this).Select(x => x.Key).ToArray())
      _network.Hosts.Remove(name);
    _link?.Dispose();
  }

  void INetworkLinkEvents.Started(string address)
  {
    _isOpening = false;
    _network.Hosts.Add(_name, this);
    _network.Lobbies[_name] = address;
    Events.Started(_name);
  }

  void INetworkLinkEvents.Failed(SessionReason reason)
  {
    _isOpening = false;
    Events.Failed(reason);
  }

  void INetworkLinkEvents.Connected(int connection)
  {
    Ends.Add(connection, new TestEnd());
    _isOpening = false;
    _movingTo = null;
    Events.Connected(connection);
  }

  void INetworkLinkEvents.Received(int connection, ReadOnlySpan<byte> data) => Events.Received(connection, data);
  bool INetworkLinkEvents.HasRoom(int connection) => Events.HasRoom(connection);

  void INetworkLinkEvents.Disconnected(int connection, SessionReason reason)
  {
    Ends[connection].Open = false;
    Events.Disconnected(connection, reason);
  }

  void INetworkLinkEvents.Error(Exception exception) => Events.Error(exception);
}
