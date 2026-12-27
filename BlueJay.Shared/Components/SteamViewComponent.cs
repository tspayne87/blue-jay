#if STEAM
using System.Globalization;
using System.Linq;
using BlueJay.Events.Interfaces;
using BlueJay.Interfaces;
using BlueJay.Shared.Views;
using BlueJay.Networking.Steam;
using BlueJay.Networking.Steam.Events;
using BlueJay.Networking.Steam.Services;
using BlueJay.UI;
using BlueJay.UI.Component;
using BlueJay.UI.Component.Attributes;
using BlueJay.UI.Component.Reactivity;

namespace BlueJay.Shared.Components
{
  /// <summary>
  /// Shows what each Steam service gives, and has a button for the ones that do something. Without Steam it only says why
  /// </summary>
  [View(@"
<Container Style=""WidthPercentage: 0.85; LeftOffset: 84; GridColumns: 4; ColumnGap: 5, 5; TextureFont: Default"">
  <Button @Select=""OnBackToTitleClick()"">Back To Title</Button>
  <Button @Select=""OnOverlayClick()"">Open Overlay</Button>
  <Button @Select=""OnSaveClick()"">Cloud Save</Button>
  <Button @Select=""OnScoresClick()"">Top Scores</Button>

  <Container Style=""ColumnSpan: 4; TextAlign: Left"">{{Session}}</Container>
  <Container Style=""ColumnSpan: 4; TextAlign: Left"">{{Progress}}</Container>
  <Container Style=""ColumnSpan: 4; TextAlign: Left"">{{Overlay}}</Container>
  <Container Style=""ColumnSpan: 4; TextAlign: Left"">{{Save}}</Container>
  <Container Style=""ColumnSpan: 4; TextAlign: Left"">{{Scores}}</Container>
  <Container for=""#line in {{Lines}}"" Style=""ColumnSpan: 4; TextAlign: Left"">{{#line}}</Container>
</Container>
    ")]
  [Component(typeof(Button))]
  public class SteamViewComponent : UIComponent
  {
    /// <summary>
    /// The file in the Steam Cloud, holds how often the button was used
    /// </summary>
    public const string SaveName = "bluejay-sample/save-count.txt";

    /// <summary>
    /// A leaderboard of Spacewar, Valve's test game
    /// </summary>
    private const string LeaderboardName = "Feet Traveled";

    /// <summary>
    /// The view collection we need to switch between
    /// </summary>
    private readonly IViewCollection _views;

    /// <summary>
    /// The connection to Steam
    /// </summary>
    private readonly ISteamSession _session;

    /// <summary>
    /// Steam's stats and achievements
    /// </summary>
    private readonly ISteamStats _stats;

    /// <summary>
    /// Steam's friends and overlay
    /// </summary>
    private readonly ISteamFriends _friends;

    /// <summary>
    /// Steam's leaderboards
    /// </summary>
    private readonly ISteamLeaderboards _leaderboards;

    /// <summary>
    /// Files in the Steam Cloud
    /// </summary>
    private readonly ISteamCloud _cloud;

    /// <summary>
    /// If Steam is available and who is playing
    /// </summary>
    public readonly ReactiveProperty<Text> Session;

    /// <summary>
    /// How many achievements and friends the player has
    /// </summary>
    public readonly ReactiveProperty<Text> Progress;

    /// <summary>
    /// What the overlay is doing
    /// </summary>
    public readonly ReactiveProperty<Text> Overlay;

    /// <summary>
    /// What happened to the save
    /// </summary>
    public readonly ReactiveProperty<Text> Save;

    /// <summary>
    /// What happened to the leaderboard
    /// </summary>
    public readonly ReactiveProperty<Text> Scores;

    /// <summary>
    /// The entries of the leaderboard
    /// </summary>
    public readonly ReactiveCollection<Text> Lines;

    /// <summary>
    /// Constructor to inject the Steam services and listen to their events
    /// </summary>
    /// <param name="views">The view collection we need to switch between</param>
    /// <param name="session">The connection to Steam</param>
    /// <param name="stats">Steam's stats and achievements</param>
    /// <param name="friends">Steam's friends and overlay</param>
    /// <param name="leaderboards">Steam's leaderboards</param>
    /// <param name="cloud">Files in the Steam Cloud</param>
    /// <param name="queue">The event queue of the view</param>
    public SteamViewComponent(IViewCollection views, ISteamSession session, ISteamStats stats, ISteamFriends friends,
      ISteamLeaderboards leaderboards, ISteamCloud cloud, IEventQueue queue)
    {
      _views = views;
      _session = session;
      _stats = stats;
      _friends = friends;
      _leaderboards = leaderboards;
      _cloud = cloud;

      Session = new ReactiveProperty<Text>(DescribeSession());
      Progress = new ReactiveProperty<Text>(DescribeProgress());
      Overlay = new ReactiveProperty<Text>("Overlay: closed");
      Save = new ReactiveProperty<Text>("Cloud: not saved yet");
      Scores = new ReactiveProperty<Text>("Leaderboard: not asked yet");
      Lines = new ReactiveCollection<Text>();

      // The queue belongs to the view, so these end with it
      queue.AddEventListener<SteamOverlayEvent>(OnOverlay);
      queue.AddEventListener<SteamShutdownEvent>(OnShutdown);
      queue.AddEventListener<SteamLeaderboardFoundEvent>(OnLeaderboardFound);
      queue.AddEventListener<SteamLeaderboardEntriesEvent>(OnEntries);
    }

    /// <summary>
    /// Goes back to the title
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnBackToTitleClick()
    {
      _views.SetCurrent<TitleView>();
      return true;
    }

    /// <summary>
    /// Opens the overlay, <see cref="OnOverlay"/> hears when it shows
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnOverlayClick()
    {
      if (!_friends.OpenOverlay(SteamOverlayPage.Achievements))
        Overlay.Value = "Overlay: not available";
      return true;
    }

    /// <summary>
    /// Reads the save, adds one to it and writes it back
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnSaveClick()
    {
      _ = int.TryParse(_cloud.ReadText(SaveName), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count);
      ++count;
      Save.Value = _cloud.WriteText(SaveName, count.ToString(CultureInfo.InvariantCulture))
        ? $"Cloud: save number {count}, {_cloud.GetQuota().AvailableBytes} bytes free"
        : "Cloud: could not save";
      return true;
    }

    /// <summary>
    /// Looks for the leaderboard, <see cref="OnLeaderboardFound"/> gets the answer
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnScoresClick()
    {
      Scores.Value = _leaderboards.Find(LeaderboardName) ? "Leaderboard: loading" : "Leaderboard: not available";
      return true;
    }

    /// <summary>
    /// A game would pause here, the player can open the overlay at any time
    /// </summary>
    private bool OnOverlay(SteamOverlayEvent evt)
    {
      Overlay.Value = evt.Active ? "Overlay: open, a game would pause now" : "Overlay: closed";
      return true;
    }

    /// <summary>
    /// The player closed Steam, the game goes on without it
    /// </summary>
    private bool OnShutdown(SteamShutdownEvent evt)
    {
      Session.Value = DescribeSession();
      Progress.Value = DescribeProgress();
      return true;
    }

    /// <summary>
    /// Asks for the best scores once the leaderboard is there
    /// </summary>
    private bool OnLeaderboardFound(SteamLeaderboardFoundEvent evt)
    {
      if (!evt.Success || !_leaderboards.DownloadTop(evt.Leaderboard, 5))
        Scores.Value = "Leaderboard: could not be found";
      return true;
    }

    /// <summary>
    /// Shows the best scores
    /// </summary>
    private bool OnEntries(SteamLeaderboardEntriesEvent evt)
    {
      Scores.Value = evt.Success ? $"Leaderboard: {evt.Leaderboard.Name}, {evt.TotalEntries} entries" : "Leaderboard: could not be loaded";
      Lines.Value = evt.Entries.Select(x => new Text($"{x.Rank}. {x.UserName}: {x.Score}")).ToList();
      return true;
    }

    /// <summary>
    /// Describes the connection to Steam
    /// </summary>
    private Text DescribeSession()
      => _session.IsReady ? $"Steam: {_session.UserName}, app {_session.AppId}" : $"Steam: {_session.Status}. {_session.StatusMessage}";

    /// <summary>
    /// Describes the player's achievements and friends, both are empty without Steam
    /// </summary>
    private Text DescribeProgress()
    {
      var achievements = _stats.GetAchievements();
      return $"Achievements: {achievements.Count(x => x.IsUnlocked)} of {achievements.Count}, friends: {_friends.GetFriends().Count}";
    }
  }
}
#endif
