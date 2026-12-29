using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using BlueJay.Networking.Connectors;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// Sessions over Steam. An address is "steam:" with the id of a lobby
/// </summary>
internal sealed partial class SteamConnector : INetworkConnector, INetworkSearch, INetworkInvites
{
  /// <summary>
  /// The connection to Steam
  /// </summary>
  private readonly SteamSession _session;

  /// <summary>
  /// Steam's lobbies
  /// </summary>
  private readonly ISteamLobbyApi _lobbies;

  /// <summary>
  /// Steam's connections
  /// </summary>
  private readonly ISteamSocketsApi _sockets;

  /// <summary>
  /// The clock for waiting
  /// </summary>
  private readonly TimeProvider _time;

  /// <summary>
  /// Which links are in which lobby
  /// </summary>
  private readonly SteamLobbyVisits _visits;

  /// <summary>
  /// What our lobbies have in common, and those of another game or version do not
  /// </summary>
  private readonly string _game;

  /// <summary>
  /// What waits for the result of a search, null when nothing does
  /// </summary>
  private Action<IReadOnlyList<FoundSession>>? _found;

  /// <inheritdoc />
  public string Name => "steam";

  /// <inheritdoc />
  public bool IsAvailable => _session.IsReady && _session.IsConnected;

  /// <inheritdoc />
  public string? LaunchAddress
    => _session.IsReady && LaunchArgument().Match(_lobbies.LaunchArguments) is { Success: true } match && ReadLobby(match.Groups[1].Value) is { } lobby
      ? lobby.ToString(CultureInfo.InvariantCulture) : null;

  /// <summary>
  /// Constructor to inject Steam and the game's settings
  /// </summary>
  /// <param name="session">The connection to Steam</param>
  /// <param name="lobbies">Steam's lobbies</param>
  /// <param name="sockets">Steam's connections</param>
  /// <param name="options">The game's settings</param>
  /// <param name="time">The clock for waiting</param>
  public SteamConnector(SteamSession session, ISteamLobbyApi lobbies, ISteamSocketsApi sockets, NetworkOptions options, TimeProvider time)
  {
    _session = session;
    _lobbies = lobbies;
    _sockets = sockets;
    _time = time;
    _visits = new SteamLobbyVisits(session, lobbies);
    _game = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{options.GameId}\0{options.GameVersion}"))); // Any length fits
    session.Closed += () => Answer([]);
  }

  /// <inheritdoc />
  public INetworkLink? Host(HostOptions options, INetworkLinkEvents events)
  {
    if (!_session.IsReady)
      return null;
    var link = Create(events);
    link.Host(options, _game);
    return link;
  }

  /// <inheritdoc />
  public INetworkLink? Join(string address, INetworkLinkEvents events)
  {
    if (!_session.IsReady || ReadLobby(address) is not { } lobby)
      return null;
    var link = Create(events);
    link.Join(lobby);
    return link;
  }

  /// <inheritdoc />
  public void Search(Action<IReadOnlyList<FoundSession>> found)
  {
    _found = found;
    _lobbies.SearchAsync(_game).ContinueWith(done => _session.Post(() =>
    {
      _ = done.Exception; // Counts as handled, there is nothing to find then
      Answer(done.IsCompletedSuccessfully
        ? done.Result.Select(x => new FoundSession(
          new NetworkAddress(Name, x.Id.ToString(CultureInfo.InvariantCulture)), x.Name, x.Members, x.MaxMembers)).ToArray()
        : []);
    }), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
  }

  /// <inheritdoc />
  public bool OpenInvite(string address)
  {
    if (!_session.IsReady || ReadLobby(address) is not { } lobby)
      return false;
    _lobbies.OpenInvite(lobby);
    return true;
  }

  /// <inheritdoc />
  public string? TakeAccepted()
  {
    var lobby = _session.RequestedLobby;
    _session.RequestedLobby = 0;
    return lobby == 0 ? null : lobby.ToString(CultureInfo.InvariantCulture);
  }

  /// <summary>
  /// Creates a link that does nothing yet
  /// </summary>
  private SteamLink Create(INetworkLinkEvents events) => new(_session, _lobbies, _sockets, _visits, _time, events);

  /// <summary>
  /// Ends the search, if there still is one
  /// </summary>
  private void Answer(IReadOnlyList<FoundSession> sessions)
  {
    var found = _found;
    _found = null;
    found?.Invoke(sessions);
  }

  /// <summary>
  /// Reads the id of a lobby, null if it makes no sense
  /// </summary>
  private static ulong? ReadLobby(string text)
    => ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var lobby) && lobby != 0 ? lobby : null;

  /// <summary>
  /// What Steam adds when an invite starts the game
  /// </summary>
  [GeneratedRegex(@"(?:^|\s)\+connect_lobby\s+(\d+)")]
  private static partial Regex LaunchArgument();
}
