namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// Keeps the player in a lobby for as long as any link needs it. Steam knows only if a player is in a lobby, so a link that is just
/// leaving would otherwise take one that is entering the same lobby with it
/// </summary>
/// <param name="session">The connection to Steam</param>
/// <param name="lobbies">Steam's lobbies</param>
internal sealed class SteamLobbyVisits(SteamSession session, ISteamLobbyApi lobbies)
{
  /// <summary>
  /// How many links are in each lobby, or about to be
  /// </summary>
  private readonly Dictionary<ulong, int> _links = new();

  /// <summary>
  /// A link enters a lobby
  /// </summary>
  public void Begin(ulong lobby) => _links[lobby] = _links.GetValueOrDefault(lobby) + 1;

  /// <summary>
  /// A link is done with a lobby
  /// </summary>
  public void End(ulong lobby)
  {
    if (--_links[lobby] > 0)
      return;
    _links.Remove(lobby);
    if (session.IsReady)
      lobbies.Leave(lobby);
  }
}
