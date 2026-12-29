using System;
using System.Linq;
using BlueJay.Events.Interfaces;
using BlueJay.Interfaces;
using BlueJay.Networking;
using BlueJay.Networking.Events;
using BlueJay.Shared.Games.Zones;
using BlueJay.Shared.Views;
using BlueJay.UI;
using BlueJay.UI.Component;
using BlueJay.UI.Component.Attributes;
using BlueJay.UI.Component.Interactivity;
using BlueJay.UI.Component.Reactivity;

namespace BlueJay.Shared.Components
{
  /// <summary>
  /// Hosts or joins a session, shows who is there and lets the host start the match
  /// </summary>
  [View(@"
<Container Style=""WidthPercentage: 0.9; HorizontalAlign: Center; TopOffset: 10; GridColumns: 4; ColumnGap: 5, 5; TextureFont: Default"">
  <Button @Select=""OnBackToTitleClick()"">Back To Title</Button>
  <Container Style=""ColumnSpan: 3; Padding: 13"">{{Status}}</Container>

  <Container if=""IsOffline"" Style=""Padding: 13; TextAlign: Left"">Your name</Container>
  <TextInput if=""IsOffline"" :Model=""Name"" Style=""NinePatch: Sample_NinePatch; Padding: 13; ColumnSpan: 3"" />
  <Container if=""IsOffline"" Style=""Padding: 13; TextAlign: Left"">Address</Container>
  <TextInput if=""IsOffline"" :Model=""Address"" Style=""NinePatch: Sample_NinePatch; Padding: 13; ColumnSpan: 3"" @KeyboardUp.Enter=""OnJoinClick()"" />
  <Button if=""IsOffline"" @Select=""OnHostClick()"">Host</Button>
  <Button if=""IsOffline"" @Select=""OnJoinClick()"">Join</Button>
  <Button if=""IsOffline"" Style=""ColumnSpan: 2"" @Select=""OnPlayAloneClick()"">Play Alone</Button>

  <Button if=""CanUseSteam"" @Select=""OnHostFriendsClick()"">Host For Friends</Button>
  <Button if=""CanUseSteam"" @Select=""OnHostPublicClick()"">Host For Everyone</Button>
  <Button if=""CanUseSteam"" Style=""ColumnSpan: 2"" @Select=""OnFindClick()"">Find Matches</Button>
  <Button for=""#found in {{Found}}"" Style=""ColumnSpan: 4"" @Select=""OnFoundClick(#found)"">{{#found.Label}}</Button>

  <Container for=""#player in {{Players}}"" Style=""ColumnSpan: 4; TextAlign: Left"">{{#player}}</Container>
  <Button if=""CanBeReady"" Style=""ColumnSpan: 2"" @Select=""OnReadyClick()"">Ready</Button>
  <Button if=""CanStart"" Style=""ColumnSpan: 2"" @Select=""OnStartClick()"">Start</Button>
  <Button if=""CanInvite"" Style=""ColumnSpan: 2"" @Select=""OnInviteClick()"">Invite Friends</Button>
  <Button if=""IsOnline"" Style=""ColumnSpan: 2"" @Select=""OnLeaveClick()"">Leave</Button>
</Container>
    ")]
  [Component(typeof(Button), typeof(TextInput))]
  public class LobbyViewComponent : UIComponent
  {
    /// <summary>
    /// The connector for direct connections
    /// </summary>
    private const string Direct = "udp";

    /// <summary>
    /// The connector for Steam. It is only there in the desktop app, while Steam is running
    /// </summary>
    private const string Steam = "steam";

    /// <summary>
    /// The most sessions to show, there is no room for more
    /// </summary>
    private const int MaxFound = 4;

    /// <summary>
    /// The view collection we need to switch between
    /// </summary>
    private readonly IViewCollection _views;

    /// <summary>
    /// This player's side of the network
    /// </summary>
    private readonly INetworkPeer _peer;

    /// <summary>
    /// Finds sessions and invites others
    /// </summary>
    private readonly INetworkDirectory _directory;

    /// <summary>
    /// The match
    /// </summary>
    private readonly ZoneMatch _match;

    /// <summary>
    /// The queue of the view
    /// </summary>
    private readonly IEventQueue _queue;

    /// <summary>
    /// What is going on, or what went wrong
    /// </summary>
    public readonly ReactiveProperty<Text> Status;

    /// <summary>
    /// The name of the player
    /// </summary>
    public readonly ReactiveProperty<Text> Name;

    /// <summary>
    /// The address to join
    /// </summary>
    public readonly ReactiveProperty<Text> Address;

    /// <summary>
    /// If there is no session
    /// </summary>
    public readonly ReactiveProperty<bool> IsOffline;

    /// <summary>
    /// If there is a session, or there will be
    /// </summary>
    public readonly ReactiveProperty<bool> IsOnline;

    /// <summary>
    /// If this player has to say when to start. The host does that by starting
    /// </summary>
    public readonly ReactiveProperty<bool> CanBeReady;

    /// <summary>
    /// If this player can start the match
    /// </summary>
    public readonly ReactiveProperty<bool> CanStart;

    /// <summary>
    /// If there is no session, and one over Steam is possible
    /// </summary>
    public readonly ReactiveProperty<bool> CanUseSteam;

    /// <summary>
    /// If friends can be invited to the session
    /// </summary>
    public readonly ReactiveProperty<bool> CanInvite;

    /// <summary>
    /// The sessions the last search found
    /// </summary>
    public readonly ReactiveCollection<FoundRow> Found;

    /// <summary>
    /// The players in the session
    /// </summary>
    public readonly ReactiveCollection<Text> Players;

    /// <summary>
    /// Constructor to inject the network and listen to its events
    /// </summary>
    /// <param name="views">The view collection we need to switch between</param>
    /// <param name="peer">This player's side of the network</param>
    /// <param name="directory">Finds sessions and invites others</param>
    /// <param name="match">The match</param>
    /// <param name="queue">The event queue of the view</param>
    public LobbyViewComponent(IViewCollection views, INetworkPeer peer, INetworkDirectory directory, ZoneMatch match, IEventQueue queue)
    {
      _views = views;
      _peer = peer;
      _directory = directory;
      _match = match;
      _queue = queue;

      Status = new ReactiveProperty<Text>("");
      Name = new ReactiveProperty<Text>(peer.PlayerName);
      Address = new ReactiveProperty<Text>("127.0.0.1");
      IsOffline = new ReactiveProperty<bool>(true);
      IsOnline = new ReactiveProperty<bool>(false);
      CanBeReady = new ReactiveProperty<bool>(false);
      CanStart = new ReactiveProperty<bool>(false);
      CanUseSteam = new ReactiveProperty<bool>(false);
      CanInvite = new ReactiveProperty<bool>(false);
      Found = new ReactiveCollection<FoundRow>();
      Players = new ReactiveCollection<Text>();
      Refresh();

      // The queue belongs to the view, so these end with it
      queue.AddEventListener<PeerStartedEvent>(x => Refresh());
      queue.AddEventListener<PlayerJoinedEvent>(x => Refresh());
      queue.AddEventListener<PlayerLeftEvent>(x => Refresh());
      queue.AddEventListener<PlayerChangedEvent>(x => Refresh());
      queue.AddEventListener<HostChangedEvent>(x => Refresh());
      queue.AddEventListener<MatchChangedEvent>(x => Refresh());
      queue.AddEventListener<SessionsFoundEvent>(x => ShowFound(x));
    }

    /// <summary>
    /// Leaves the session and goes back to the title
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnBackToTitleClick()
    {
      _peer.Leave();
      _views.SetCurrent<TitleView>();
      return true;
    }

    /// <summary>
    /// Starts a session others can join with the address
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnHostClick() => Host(Direct, SessionVisibility.Private);

    /// <summary>
    /// Starts a session on Steam that friends can join
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnHostFriendsClick() => Host(Steam, SessionVisibility.Friends);

    /// <summary>
    /// Starts a session on Steam that anyone can find
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnHostPublicClick() => Host(Steam, SessionVisibility.Public);

    /// <summary>
    /// Looks for sessions that are open for everyone
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnFindClick()
    {
      Found.Value = Array.Empty<FoundRow>();
      _match.Notice = _directory.Search() ? "Searching" : "Could not search";
      return Refresh();
    }

    /// <summary>
    /// Joins a session that was found
    /// </summary>
    /// <param name="found">The session</param>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnFoundClick(FoundRow found)
    {
      _peer.PlayerName = Name.Value;
      return Try(_peer.Join(found.Address), "Could not join");
    }

    /// <summary>
    /// Lets the player pick friends to invite
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnInviteClick()
    {
      _directory.OpenInvite();
      return true;
    }

    /// <summary>
    /// Joins the session at the address
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnJoinClick()
    {
      _peer.PlayerName = Name.Value;
      var text = ((string)Address.Value).Trim();

      // Players do not have to type how to connect, unless it is not directly
      if (!text.StartsWith($"{Direct}:", StringComparison.OrdinalIgnoreCase) && !text.StartsWith($"{Steam}:", StringComparison.OrdinalIgnoreCase))
        text = $"{Direct}:{text}";
      return Try(NetworkAddress.TryParse(text.ToLowerInvariant(), out var address) && _peer.Join(address), "That is not an address");
    }

    /// <summary>
    /// Starts a match without a session. Every message is then handled right here
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnPlayAloneClick()
    {
      _peer.PlayerName = Name.Value;
      return Start();
    }

    /// <summary>
    /// Tells everyone this player is ready, or not anymore
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnReadyClick()
    {
      _peer.SetReady(!_peer.LocalPlayer.IsReady);
      return Refresh();
    }

    /// <summary>
    /// Starts the match for everyone
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnStartClick() => !IsEveryoneReady() || Start();

    /// <summary>
    /// Leaves the session, which goes on without this player
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnLeaveClick()
    {
      _peer.Leave();
      return Refresh();
    }

    /// <summary>
    /// Starts a session
    /// </summary>
    /// <param name="connector">How others connect</param>
    /// <param name="visibility">Who can find it</param>
    private bool Host(string connector, SessionVisibility visibility)
    {
      _peer.PlayerName = Name.Value;
      return Try(_peer.Host(new HostOptions
      {
        Name = $"{_peer.PlayerName}'s match",
        MaxPlayers = 4,
        Connector = connector,
        Visibility = visibility
      }), "Could not host");
    }

    /// <summary>
    /// Shows what a search found
    /// </summary>
    private bool ShowFound(SessionsFoundEvent evt)
    {
      if (_peer.State != NetworkState.Offline)
        return true;
      Found.Value = evt.Sessions.Take(MaxFound).Select(x => new FoundRow($"{x.Name}: {x.Players} of {x.MaxPlayers}", x.Address)).ToArray();
      _match.Notice = evt.Sessions.Count == 0 ? "No matches found" : "Pick a match to join";
      return Refresh();
    }

    /// <summary>
    /// Sends the new match to everyone, this player too. Now and not in the next frame, as someone could join in between and would not be
    /// part of it
    /// </summary>
    private bool Start()
    {
      _queue.DispatchEventNow(NetworkMessage.ToEveryone(ZoneMatch.NewMatch(_peer.Players.Select(x => (x.Id, x.Name)))));
      return true;
    }

    /// <summary>
    /// If this player hosts, and all others are there and ready
    /// </summary>
    private bool IsEveryoneReady()
      => _peer.State == NetworkState.Hosting && _peer.Players.Count > 1 && _peer.Players.All(x => x.IsHost || x.IsReady);

    /// <summary>
    /// Shows the problem if something could not even be tried
    /// </summary>
    private bool Try(bool worked, string problem)
    {
      _match.Notice = worked ? string.Empty : problem;
      return Refresh();
    }

    /// <summary>
    /// Shows the session as it is now
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    private bool Refresh()
    {
      var offline = _peer.State == NetworkState.Offline;
      IsOffline.Value = offline;
      IsOnline.Value = !offline;
      CanUseSteam.Value = offline && _directory.Connectors.Contains(Steam);
      CanInvite.Value = _peer.Address?.Connector == Steam;
      if (!offline)
        Found.Value = Array.Empty<FoundRow>();
      CanBeReady.Value = _peer.State == NetworkState.Joined;
      CanStart.Value = IsEveryoneReady();
      Players.Value = offline
        ? Array.Empty<Text>()
        : _peer.Players.Select(x => new Text($"{x.Name}{(x.IsLocal ? " (you)" : "")}: {(x.IsHost ? "host" : x.IsReady ? "ready" : "not ready")}")).ToArray();
      Status.Value = _peer.State switch
      {
        NetworkState.Offline when _match.Notice.Length > 0 => _match.Notice,
        NetworkState.Offline => "Host a match, or join one",
        NetworkState.Hosting => $"Others can join {(_peer.Address?.Connector == Direct ? _peer.Address?.Value : _peer.Address)}",
        NetworkState.Joined => $"In the lobby of {_peer.HostPlayer.Name}",
        _ => "Connecting"
      };
      return true;
    }

    /// <summary>
    /// One session in the list
    /// </summary>
    /// <param name="Label">The name, and how many are in it</param>
    /// <param name="Address">Where it is</param>
    public readonly record struct FoundRow(Text Label, NetworkAddress Address);
  }
}
