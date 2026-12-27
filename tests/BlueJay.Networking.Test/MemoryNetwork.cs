using BlueJay.Networking.Connectors;

namespace BlueJay.Networking.Test;

/// <summary>
/// A network inside one process. Everything sent arrives with the next <see cref="Step"/>, and like on a real network closing a
/// connection loses what is still on its way
/// </summary>
internal sealed class MemoryNetwork
{
  public readonly Dictionary<string, MemoryLink> Hosts = new();
  public readonly List<MemoryLink> Links = new();

  /// <summary>
  /// Delivers what is on its way
  /// </summary>
  public void Step()
  {
    foreach (var end in Links.SelectMany(x => x.Ends.Values).ToArray())
      for (var count = end.OnItsWay.Count; count > 0 && end.OnItsWay.TryDequeue(out var deliver); --count)
        deliver();
  }
}

/// <summary>
/// Reaches the hosts of one <see cref="MemoryNetwork"/>
/// </summary>
internal sealed class MemoryConnector(MemoryNetwork network, string name = "memory") : INetworkConnector
{
  public string Name => name;
  public bool IsAvailable { get; set; } = true;
  public MemoryLink? Last;

  public INetworkLink? Host(HostOptions options, INetworkLinkEvents events)
  {
    Last = new MemoryLink(network, events);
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
    Last = new MemoryLink(network, events);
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
internal sealed class MemoryEnd
{
  public required MemoryLink Link;
  public required int Id;
  public MemoryEnd Other = null!;
  public bool Open = true;

  /// <summary>
  /// What this side sent and the other side did not get yet
  /// </summary>
  public readonly Queue<Action> OnItsWay = new();
}

/// <summary>
/// The connections of one session on a <see cref="MemoryNetwork"/>
/// </summary>
internal sealed class MemoryLink : INetworkLink
{
  private readonly MemoryNetwork _network;
  public readonly INetworkLinkEvents Events;
  public readonly Dictionary<int, MemoryEnd> Ends = new();
  public readonly HashSet<int> Full = new();
  public bool? Joinable;
  public bool Disposed;

  public MemoryLink(MemoryNetwork network, INetworkLinkEvents events)
  {
    _network = network;
    Events = events;
    network.Links.Add(this);
  }

  public void Connect(MemoryLink host)
  {
    var here = Add();
    var there = host.Add();
    (here.Other, there.Other) = (there, here);
    host.Events.Connected(there.Id);
    Events.Connected(here.Id);
  }

  public void Update() => Assert.False(Disposed);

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

  private MemoryEnd Add()
  {
    var end = new MemoryEnd { Link = this, Id = Ends.Count + 1 };
    Ends.Add(end.Id, end);
    return end;
  }
}

/// <summary>
/// Stands in for a session, to send packets no session would
/// </summary>
internal sealed class RawEvents : INetworkLinkEvents
{
  public readonly List<byte[]> Packets = new();
  public SessionReason? Ended;
  public void Started(string address) { }
  public void Failed(SessionReason reason) => Ended = reason;
  public void Connected(int connection) { }
  public void Received(int connection, ReadOnlySpan<byte> data) => Packets.Add(data.ToArray());
  public bool HasRoom(int connection) => true;
  public void Disconnected(int connection, SessionReason reason) => Ended = reason;
  public void Error(Exception exception) { }
}
