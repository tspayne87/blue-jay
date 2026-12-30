using BlueJay.Networking.Connectors;

namespace BlueJay.Networking.Test;

/// <summary>
/// A network inside one process. Everything sent arrives with the next <see cref="Step"/>, and like on a real network closing a
/// connection loses what is still on its way
/// </summary>
internal sealed class TestNetwork : IDisposable
{
  public readonly Dictionary<string, TestLink> Hosts = new();
  public readonly List<TestLink> Links = new();

  /// <summary>
  /// How many timings to try in tests with random ones
  /// </summary>
  public const int Timings = 300;

  /// <summary>
  /// If what a player sent waits outside when there is no room, instead of ending the connection
  /// </summary>
  public readonly bool KeepsWhatHasNoRoom = false;

  /// <summary>
  /// If packets get lost, late and out of order
  /// </summary>
  public readonly bool IsBad = false;

  /// <summary>
  /// Delivers what is on its way
  /// </summary>
  /// <returns>Will return true, as here only the number of steps says how long to go on</returns>
  public bool Step()
  {
    foreach (var end in Links.SelectMany(x => x.Ends.Values).ToArray())
      for (var count = end.OnItsWay.Count; count > 0 && end.OnItsWay.TryDequeue(out var deliver); --count)
        deliver();
    return true;
  }

  public void Dispose() { }
}

/// <summary>
/// Reaches the hosts of one <see cref="TestNetwork"/>
/// </summary>
internal sealed class TestConnector(TestNetwork network, string name = "memory") : INetworkConnector
{
  public string Name => name;
  public bool IsAvailable { get; set; } = true;
  public TestLink? Last;

  public INetworkLink? Host(HostOptions options, INetworkLinkEvents events)
  {
    Last = new TestLink(network, events);
    if (!network.Hosts.TryAdd(options.Name, Last))
      events.Failed(SessionReason.Error);
    else
      events.Started(options.Name);
    return Last;
  }

  public INetworkLink? Join(string address, INetworkLinkEvents events)
  {
    if (address == "nonsense")
      return null;
    Last = new TestLink(network, events);
    if (address == "silent")
      return Last;
    if (!network.Hosts.TryGetValue(address, out var host))
      events.Failed(SessionReason.NotFound);
    else
      Last.Connect(host);
    return Last;
  }
}

/// <summary>
/// One side of a connection
/// </summary>
internal sealed class TestEnd
{
  public required TestLink Link;
  public required int Id;
  public TestEnd Other = null!;
  public bool Open = true;

  /// <summary>
  /// What this side sent and the other side did not get yet
  /// </summary>
  public readonly Queue<Action> OnItsWay = new();
}

/// <summary>
/// The connections of one session on a <see cref="TestNetwork"/>
/// </summary>
internal sealed class TestLink : INetworkLink
{
  private readonly TestNetwork _network;
  public readonly INetworkLinkEvents Events;
  public readonly Dictionary<int, TestEnd> Ends = new();
  public readonly HashSet<int> Full = new();
  public bool? Joinable;
  public bool Disposed;
  public bool IsCutOff;
  public bool CanHost = true;
  public string? MovingTo;
  public int Attempts;

  /// <summary>
  /// Where this link can be reached once it is a host
  /// </summary>
  public string Address => $"link {_network.Links.IndexOf(this)}";

  public TestLink(TestNetwork network, INetworkLinkEvents events)
  {
    _network = network;
    Events = events;
    network.Links.Add(this);
  }

  public void Connect(TestLink host)
  {
    var here = Add();
    var there = host.Add();
    (here.Other, there.Other) = (there, here);
    host.Events.Connected(there.Id);
    Events.Connected(here.Id);
  }

  public void Update()
  {
    Assert.False(Disposed);
    if (MovingTo == null || IsCutOff)
      return;
    ++Attempts;
    if (_network.Hosts.TryGetValue(MovingTo, out var host) && !host.IsCutOff)
    {
      MovingTo = null;
      Connect(host);
    }
  }

  public string? GetAddress(int connection)
  {
    var other = Ends[connection].Other.Link;
    return other.CanHost ? other.Address : null;
  }

  /// <summary>
  /// Where this link connects from, by default the same for everyone
  /// </summary>
  public string Source = "here";

  public string GetSource(int connection) => Ends[connection].Other?.Link.Source ?? string.Empty;

  public void HandOver(int connection) => Assert.True(Ends[connection].Open);

  public string MoveTo(string address)
  {
    Assert.DoesNotContain(Ends.Values, x => x.Open);
    return MovingTo = address;
  }

  public void TakeOver(HostOptions options)
  {
    Assert.DoesNotContain(Ends.Values, x => x.Open);
    if (!CanHost)
    {
      Events.Failed(SessionReason.Error);
      return;
    }
    _network.Hosts.Add(Address, this);
    Events.Started(Address);
  }

  /// <summary>
  /// Pulls the plug: everything on its way is lost, both sides time out, and no new connection works
  /// </summary>
  public void CutOff()
  {
    IsCutOff = true;
    foreach (var end in Ends.Values.Where(x => x.Open))
      foreach (var side in new[] { end, end.Other })
      {
        side.OnItsWay.Clear();
        if (side.Open)
          side.Link.Events.Disconnected(side.Id, SessionReason.TimedOut);
        side.Open = false;
      }
  }

  public bool Send(int connection, ReadOnlySpan<byte> data, Delivery delivery)
  {
    Assert.False(Disposed);
    if (!Ends.TryGetValue(connection, out var end) || !end.Open || Full.Contains(connection))
      return false;
    var copy = data.ToArray();
    end.OnItsWay.Enqueue(() =>
    {
      if (end.Other.Open)
        end.Other.Link.Events.Received(end.Other.Id, copy);
    });
    return true;
  }

  public void Disconnect(int connection, SessionReason reason)
  {
    if (!Ends.TryGetValue(connection, out var end) || !end.Open)
      return;
    end.Open = false;
    end.OnItsWay.Clear();
    end.OnItsWay.Enqueue(() =>
    {
      if (!end.Other.Open)
        return;
      end.Other.Open = false;
      end.Other.Link.Events.Disconnected(end.Other.Id, reason);
    });
  }

  /// <summary>
  /// Loses every connection without telling the other side
  /// </summary>
  public void Lose(SessionReason reason)
  {
    foreach (var end in Ends.Values.Where(x => x.Open))
    {
      end.Open = false;
      Events.Disconnected(end.Id, reason);
    }
  }

  public void SetJoinable(bool joinable) => Joinable = joinable;

  public int? GetPing(int connection) => Ends.ContainsKey(connection) ? 40 + connection : null;

  public void Dispose()
  {
    if (Disposed)
      return;
    foreach (var id in Ends.Keys)
      Disconnect(id, SessionReason.Left);
    Disposed = true;
    foreach (var name in _network.Hosts.Where(x => x.Value == this).Select(x => x.Key).ToArray())
      _network.Hosts.Remove(name);
  }

  private TestEnd Add()
  {
    var end = new TestEnd { Link = this, Id = Ends.Count + 1 };
    Ends.Add(end.Id, end);
    return end;
  }
}
