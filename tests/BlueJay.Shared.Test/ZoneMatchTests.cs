using BlueJay.Networking;
using BlueJay.Shared.Games.Zones;
using BlueJay.Shared.Games.Zones.Messages;

namespace BlueJay.Shared.Test;

/// <summary>
/// Tests for the rules of zones, without a network
/// </summary>
public class ZoneMatchTests
{
  private static ZoneMatch Match(params int[] players)
  {
    var match = new ZoneMatch();
    match.Load(ZoneMatch.NewMatch(players.Select(x => (x, $"P{x}"))));
    return match;
  }

  [Fact]
  public void PlayersTakeTurns()
  {
    var match = Match(4, 7);
    Assert.False(match.Place(7, 0));
    Assert.True(match.Place(4, 0));
    Assert.False(match.Place(4, 1));
    Assert.False(match.Place(7, 0)); // Taken
    Assert.False(match.Place(7, 25)); // Not on the grid
    Assert.True(match.Place(7, 24));
    Assert.True(match.IsTurnOf(4));
    Assert.Equal([0, 1], new[] { match.GetSeat(0), match.GetSeat(24) });
  }

  [Fact]
  public void NeighborsAreWorthMoreButNotAroundTheEdge()
  {
    var match = Match(1);
    match.Place(1, 4);
    match.Place(1, 5); // The next number, but the other side of the grid
    Assert.Equal(2, match.GetScore(0));
    match.Place(1, 9); // Below 4
    Assert.Equal(5, match.GetScore(0));
    for (var cell = 0; cell < 25; ++cell)
      match.Place(1, cell);
    Assert.True(match.IsOver);
    Assert.False(match.IsTurnOf(1));
    Assert.Equal(25 + 2 * 40, match.GetScore(0)); // 40 pairs, each counted by both
  }

  [Fact]
  public void LeavingGivesTheTurnAwayAndKeepsTheZones()
  {
    var match = Match(1, 2, 3);
    match.Place(1, 0);
    match.RemovePlayer(2);
    match.RemovePlayer(2);
    Assert.True(match.IsTurnOf(3));
    match.RemovePlayer(1);
    Assert.True(match.IsTurnOf(3));
    match.Place(3, 1);
    Assert.True(match.IsTurnOf(3)); // Nobody else is left
    Assert.Equal(1, match.GetScore(0));
    match.AddPlayer(9, "Late");
    Assert.Equal(4, match.Seats.Count);
    match.Place(3, 2);
    Assert.True(match.IsTurnOf(9));
  }

  [Fact]
  public void TheWholeMatchCanBeSent()
  {
    var match = Match(1, 2);
    match.Place(1, 12);
    match.RemovePlayer(1);
    var copy = new ZoneMatch();
    copy.Load(Copy(match.GetState()));
    Assert.Equal(match.Seats, copy.Seats);
    Assert.Equal(match.CurrentSeat, copy.CurrentSeat);
    Assert.Equal(0, copy.GetSeat(12));

    // The copy is its own
    copy.Place(2, 0);
    Assert.True(match.IsFree(0));
  }

  [Fact]
  public void AMatchThatMakesNoSenseIsNotRead()
  {
    var seat = new ZoneSeat(1, "A", true);
    var cells = new byte[25];
    Copy(new MatchState([seat], cells, 0));
    foreach (var wrong in new[]
    {
      new MatchState([], cells, 0),
      new MatchState([seat], cells, 1),
      new MatchState([seat], new byte[24], 0),
      new MatchState([seat], Enumerable.Repeat((byte)1, 25).ToArray(), 0)
    })
      Assert.Throws<InvalidDataException>(() => Copy(wrong));
  }

  private static MatchState Copy(MatchState state)
  {
    var writer = new NetworkWriter();
    state.Write(writer);
    return MatchState.Read(new NetworkReader(writer.Written.ToArray()));
  }
}
