using BlueJay.Networking.Connectors;
using BlueJay.Networking.Events;

namespace BlueJay.Networking.Test;

/// <summary>
/// Tests for searching with any connector
/// </summary>
public class DirectoryTests : NetworkTests
{
  private sealed class FakeSearch(string name) : INetworkConnector, INetworkSearch
  {
    public readonly List<Action<IReadOnlyList<FoundSession>>> Searches = new();
    public string Name => name;
    public bool IsAvailable { get; set; } = true;
    public INetworkLink? Host(HostOptions options, INetworkLinkEvents events) => null;
    public INetworkLink? Join(string address, INetworkLinkEvents events) => null;
    public void Search(Action<IReadOnlyList<FoundSession>> found) => Searches.Add(found);
  }

  [Fact]
  public void EachConnectorAnswersOnItsOwn()
  {
    using var world = NewWorld();
    var game = world.Add("Ann");
    var (first, second, gone) = (new FakeSearch("first"), new FakeSearch("second"), new FakeSearch("gone") { IsAvailable = false });
    var directory = new NetworkDirectory([first, new TestConnector(world.Network), second, gone], game.Peer);
    Assert.Equal(["first", "memory", "second"], directory.Connectors);
    Assert.False(directory.IsSearching);
    Assert.True(directory.Search());
    Assert.True(directory.IsSearching);
    Assert.Empty(gone.Searches);

    var session = new FoundSession(new NetworkAddress("second", "x"), "Room", 1, 4);
    var thread = new Thread(() => second.Searches[0]([session]));
    thread.Start();
    thread.Join();
    Assert.Empty(game.View.Events); // Only on the game thread
    directory.Update(game.View.Queue);
    Assert.Equal("second", game.Got<SessionsFoundEvent>().Connector);
    Assert.Same(session, Assert.Single(game.Got<SessionsFoundEvent>().Sessions));
    Assert.Equal(Environment.CurrentManagedThreadId, game.View.EventThread);

    // The first is still busy, so only the second starts again
    Assert.True(directory.Search());
    Assert.Single(first.Searches);
    Assert.Equal(2, second.Searches.Count);
  }

  [Fact]
  public void NamesOfFoundSessionsAreCleaned()
  {
    using var world = NewWorld();
    var game = world.Add("Ann");
    var connector = new FakeSearch("first");
    var directory = new NetworkDirectory([connector], game.Peer);
    directory.Search();
    var address = new NetworkAddress("first", "x");
    connector.Searches[0]([new(address, "Ro\nom\u202E", 1, 4), new(address, new string('x', 5000), 1, 4)]);
    directory.Update(game.View.Queue);
    Assert.Equal(["Room", new string('x', 128)], game.Got<SessionsFoundEvent>().Sessions.Select(x => x.Name));
  }

  [Fact]
  public void AListenerCanSearchAgain()
  {
    using var world = NewWorld();
    var game = world.Add("Ann");
    var connector = new FakeSearch("first");
    var directory = new NetworkDirectory([connector], game.Peer);
    game.View.OnEvent = _ => directory.Search();
    directory.Search();
    connector.Searches[0]([]);
    directory.Update(game.View.Queue);
    Assert.Empty(game.Got<SessionsFoundEvent>().Sessions);
    Assert.Equal(2, connector.Searches.Count);
    Assert.True(directory.IsSearching);
  }

  [Fact]
  public void WithoutAConnectorThatCanSearchNothingComes()
  {
    using var world = NewWorld();
    var game = world.Host();
    var directory = new NetworkDirectory([new TestConnector(world.Network)], game.Peer);
    Assert.False(directory.Search());
    Assert.False(directory.OpenInvite());
    Assert.Null(directory.LaunchAddress);
  }

  private sealed class FakeInvites(TestConnector inner) : INetworkConnector, INetworkInvites
  {
    public readonly List<string> Opened = new();
    public string? Accepted;
    public string Name => inner.Name;
    public bool IsAvailable => true;
    public INetworkLink? Host(HostOptions options, INetworkLinkEvents events) => inner.Host(options, events);
    public INetworkLink? Join(string address, INetworkLinkEvents events) => inner.Join(address, events);
    public string? LaunchAddress { get; set; }
    public bool OpenInvite(string address)
    {
      Opened.Add(address);
      return true;
    }
    public string? TakeAccepted() => Interlocked.Exchange(ref Accepted, null);
  }

  [Fact]
  public void InvitesAreForTheCurrentSession()
  {
    using var world = NewWorld();
    var game = world.Add("Ann");
    var invites = new FakeInvites(game.Connector);
    var directory = new NetworkDirectory([new FakeSearch("other"), invites], game.Peer);
    Assert.False(directory.OpenInvite()); // Not in a session
    Assert.True(game.Peer.Host(new HostOptions { Name = "room" }));
    Assert.False(directory.OpenInvite()); // Not yet
    world.Frames();
    Assert.True(directory.OpenInvite());
    Assert.Equal(["room"], invites.Opened);

    Assert.Null(directory.LaunchAddress);
    invites.LaunchAddress = "x";
    Assert.Equal(new NetworkAddress("memory", "x"), directory.LaunchAddress);
  }

  [Fact]
  public void AnAcceptedInviteWaitsUntilTheViewReceives()
  {
    using var world = NewWorld();
    var game = world.Add("Ann");
    var invites = new FakeInvites(game.Connector) { Accepted = "there" };
    var directory = new NetworkDirectory([invites], game.Peer);
    game.Peer.IsReceiving = false;
    directory.Update(game.View.Queue);
    Assert.Empty(game.View.Events);
    game.Peer.IsReceiving = true;
    directory.Update(game.View.Queue);
    directory.Update(game.View.Queue);
    Assert.Equal(new NetworkAddress("memory", "there"), game.Got<InviteAcceptedEvent>().Address);
  }
}
