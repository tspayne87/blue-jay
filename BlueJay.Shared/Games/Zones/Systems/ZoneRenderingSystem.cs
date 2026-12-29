using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Core.Containers;
using BlueJay.Networking;
using BlueJay.Shared.Games.Zones.Addons;
using BlueJay.Shared.Games.Zones.EventListeners;
using Microsoft.Xna.Framework;

namespace BlueJay.Shared.Games.Zones.Systems
{
  /// <summary>
  /// Draws the grid, and a note while the session looks for its next host
  /// </summary>
  public class ZoneRenderingSystem : IDrawSystem
  {
    /// <summary>
    /// The sprite batch to draw to the screen
    /// </summary>
    private readonly ISpriteBatchContainer _batch;

    /// <summary>
    /// The fonts
    /// </summary>
    private readonly IFontCollection _fonts;

    /// <summary>
    /// The match
    /// </summary>
    private readonly ZoneMatch _match;

    /// <summary>
    /// This player's side of the network
    /// </summary>
    private readonly INetworkPeer _peer;

    /// <summary>
    /// The cells
    /// </summary>
    private readonly IQuery<ZoneAddon, BoundsAddon> _cells;

    /// <summary>
    /// Constructor to inject what is drawn, and what to draw it with
    /// </summary>
    /// <param name="batch">The sprite batch to draw to the screen</param>
    /// <param name="fonts">The fonts</param>
    /// <param name="match">The match</param>
    /// <param name="peer">This player's side of the network</param>
    /// <param name="cells">The cells</param>
    public ZoneRenderingSystem(
      ISpriteBatchContainer batch, IFontCollection fonts, ZoneMatch match, INetworkPeer peer, IQuery<ZoneAddon, BoundsAddon> cells)
    {
      _batch = batch;
      _fonts = fonts;
      _match = match;
      _peer = peer;
      _cells = cells;
    }

    /// <inheritdoc />
    public void OnDraw()
    {
      _batch.Begin();
      foreach (var entity in _cells)
      {
        var bounds = entity.GetAddon<BoundsAddon>().Bounds;
        var color = ZoneColors.Get(_match.GetSeat(entity.GetAddon<ZoneAddon>().Cell));
        _batch.DrawRectangle(bounds.Width, bounds.Height, bounds.Location.ToVector2(), color);
      }

      // There is no event for this, as nothing has to be done. Zones can still be placed, the next host gets them
      if (_peer.State == NetworkState.ChangingHost)
        _batch.DrawString(_fonts.TextureFonts["Default"], "Looking for the next host", new Vector2(ZoneBoundsListener.PanelWidth + 16, 16), Color.Black);
      _batch.End();
    }
  }
}
