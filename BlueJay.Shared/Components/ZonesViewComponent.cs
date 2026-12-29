using System.Linq;
using BlueJay.Events.Interfaces;
using BlueJay.Networking;
using BlueJay.Networking.Events;
using BlueJay.Shared.Games.Zones;
using BlueJay.Shared.Games.Zones.Messages;
using BlueJay.UI;
using BlueJay.UI.Component;
using BlueJay.UI.Component.Attributes;
using BlueJay.UI.Component.Reactivity;
using Microsoft.Xna.Framework;

namespace BlueJay.Shared.Components
{
  /// <summary>
  /// Shows whose turn it is and the scores, next to the grid
  /// </summary>
  [View(@"
<Container Style=""Width: 270; TopOffset: 8; LeftOffset: 8; ColumnGap: 5, 5; TextureFont: Default"">
  <Button @Select=""OnLeaveClick()"">Leave</Button>
  <Button if=""CanEnd"" @Select=""OnEndClick()"">Back To Lobby</Button>
  <Container Style=""Padding: 8"">{{Turn}}</Container>
  <Container for=""#seat in {{Seats}}"" Style=""Padding: 8; TextAlign: Left; BackgroundColor: {{#seat.Color}}"">{{#seat.Label}}</Container>
  <Container Style=""Padding: 8"">{{Message}}</Container>
</Container>
    ")]
  [Component(typeof(Button))]
  public class ZonesViewComponent : UIComponent
  {
    /// <summary>
    /// This player's side of the network
    /// </summary>
    private readonly INetworkPeer _peer;

    /// <summary>
    /// The match
    /// </summary>
    private readonly ZoneMatch _match;

    /// <summary>
    /// The queue of the view
    /// </summary>
    private readonly IEventQueue _queue;

    /// <summary>
    /// Whose turn it is, or who won
    /// </summary>
    public readonly ReactiveProperty<Text> Turn;

    /// <summary>
    /// What the host told only this player
    /// </summary>
    public readonly ReactiveProperty<Text> Message;

    /// <summary>
    /// If this player can take everyone back to the lobby
    /// </summary>
    public readonly ReactiveProperty<bool> CanEnd;

    /// <summary>
    /// The players and their scores
    /// </summary>
    public readonly ReactiveCollection<SeatRow> Seats;

    /// <summary>
    /// Constructor to inject the match and listen to its events
    /// </summary>
    /// <param name="peer">This player's side of the network</param>
    /// <param name="match">The match</param>
    /// <param name="queue">The event queue of the view</param>
    public ZonesViewComponent(INetworkPeer peer, ZoneMatch match, IEventQueue queue)
    {
      _peer = peer;
      _match = match;
      _queue = queue;

      Turn = new ReactiveProperty<Text>("");
      Message = new ReactiveProperty<Text>("");
      CanEnd = new ReactiveProperty<bool>(false);
      Seats = new ReactiveCollection<SeatRow>();

      // The queue belongs to the view, so these end with it
      queue.AddEventListener<MatchChangedEvent>(x => Refresh());
      queue.AddEventListener<HostChangedEvent>(x => Refresh());
      queue.AddEventListener<NetworkMessage<ClientMessage>>(x =>
      {
        Message.Value = x.Data.Text;
        return true;
      });
    }

    /// <summary>
    /// Leaves the session, the others go on. The view hears about it with an event
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnLeaveClick()
    {
      if (_peer.State == NetworkState.Offline)
        return OnEndClick();
      _peer.Leave();
      return true;
    }

    /// <summary>
    /// Takes everyone back to the lobby
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    public bool OnEndClick()
    {
      _queue.DispatchEvent(NetworkMessage.ToEveryone(new MatchEnded()));
      return true;
    }

    /// <summary>
    /// Shows the match as it is now
    /// </summary>
    /// <returns>Will return true to continue propagation</returns>
    private bool Refresh()
    {
      Message.Value = "";
      if (!_match.IsRunning)
        return true;

      CanEnd.Value = _peer.State == NetworkState.Hosting;
      Seats.Value = _match.Seats
        .Select((x, i) => new SeatRow($"{x.Name}: {_match.GetScore(i)}{(x.IsPlaying ? "" : " (left)")}", ZoneColors.Get((byte)i)))
        .ToArray();
      Turn.Value = _match.IsOver ? DescribeEnd()
        : _match.IsTurnOf(_peer.LocalPlayer.Id) ? "Your turn"
        : $"{_match.Seats[_match.CurrentSeat].Name} is next";
      return true;
    }

    /// <summary>
    /// Says who won
    /// </summary>
    private string DescribeEnd()
    {
      var best = _match.Seats.Select((x, i) => _match.GetScore(i)).Max();
      var winners = _match.Seats.Where((x, i) => _match.GetScore(i) == best).Select(x => x.Name).ToArray();
      return winners.Length == 1 ? $"{winners[0]} wins" : $"Draw: {string.Join(", ", winners)}";
    }

    /// <summary>
    /// One player in the list
    /// </summary>
    /// <param name="Label">The name and the score</param>
    /// <param name="Color">The color of the player's zones</param>
    public readonly record struct SeatRow(Text Label, Color Color);
  }
}
