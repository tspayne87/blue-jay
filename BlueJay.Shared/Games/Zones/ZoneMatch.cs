using System;
using System.Collections.Generic;
using System.Linq;
using BlueJay.Shared.Games.Zones.Messages;

namespace BlueJay.Shared.Games.Zones
{
  /// <summary>
  /// The match and its rules: players take turns to place a zone on the grid. A zone is worth 1 point, and 1 more for each zone of the
  /// same player next to it. Every player keeps all of it, because everyone can become the host. A singleton, as the lobby and the
  /// grid are different views
  /// </summary>
  public class ZoneMatch
  {
    /// <summary>
    /// The columns and rows of the grid
    /// </summary>
    public const int Size = 5;

    /// <summary>
    /// The most players there can ever have been in one match
    /// </summary>
    public const int MaxSeats = 200;

    /// <summary>
    /// What a cell without a zone holds instead of the number of a seat
    /// </summary>
    public const byte Empty = 255;

    /// <summary>
    /// The seat each cell belongs to
    /// </summary>
    private byte[] _cells = NewCells();

    /// <summary>
    /// Everyone who is or was in the match, in the order of their turns
    /// </summary>
    private List<ZoneSeat> _seats = new();

    /// <summary>
    /// Everyone who is or was in the match, in the order of their turns
    /// </summary>
    public IReadOnlyList<ZoneSeat> Seats => _seats;

    /// <summary>
    /// The seat whose turn it is
    /// </summary>
    public int CurrentSeat { get; private set; }

    /// <summary>
    /// If there is a match, also when it is over and everyone looks at the scores
    /// </summary>
    public bool IsRunning => _seats.Count > 0;

    /// <summary>
    /// If the grid is full
    /// </summary>
    public bool IsOver => IsRunning && !_cells.Contains(Empty);

    /// <summary>
    /// What to tell the player in the lobby, such as why the session ended
    /// </summary>
    public string Notice { get; set; } = string.Empty;

    /// <summary>
    /// Creates the state a new match starts with
    /// </summary>
    /// <param name="players">The ids and names of the players, in the order of their turns</param>
    /// <returns>Will return the state to send to everyone</returns>
    public static MatchState NewMatch(IEnumerable<(int Id, string Name)> players)
      => new(players.Select(x => new ZoneSeat(x.Id, x.Name, true)).ToArray(), NewCells(), 0);

    /// <summary>
    /// The whole match, for a player who joins and for everyone after the host changed
    /// </summary>
    public MatchState GetState() => new(_seats.ToArray(), _cells.ToArray(), (byte)CurrentSeat);

    /// <summary>
    /// Replaces the match with what the host says
    /// </summary>
    /// <param name="state">The whole match</param>
    public void Load(MatchState state)
    {
      _seats = state.Seats.ToList();
      _cells = state.Cells.ToArray();
      CurrentSeat = state.CurrentSeat;
      Notice = string.Empty;
    }

    /// <summary>
    /// Ends the match
    /// </summary>
    public void Clear()
    {
      _seats.Clear();
      _cells = NewCells();
      CurrentSeat = 0;
    }

    /// <summary>
    /// If it is this player's turn
    /// </summary>
    /// <param name="playerId">The id of the player</param>
    public bool IsTurnOf(int playerId)
      => IsRunning && !IsOver && _seats[CurrentSeat].IsPlaying && _seats[CurrentSeat].PlayerId == playerId;

    /// <summary>
    /// If this cell is on the grid and has no zone yet
    /// </summary>
    /// <param name="cell">The number of the cell</param>
    public bool IsFree(int cell) => cell >= 0 && cell < _cells.Length && _cells[cell] == Empty;

    /// <summary>
    /// The seat a cell belongs to, <see cref="Empty"/> if it has no zone
    /// </summary>
    /// <param name="cell">The number of the cell</param>
    public byte GetSeat(int cell) => _cells[cell];

    /// <summary>
    /// Places a zone and gives the turn to the next player. Does nothing if that is against the rules
    /// </summary>
    /// <param name="playerId">The id of the player</param>
    /// <param name="cell">The number of the cell</param>
    /// <returns>Will return true if the zone was placed</returns>
    public bool Place(int playerId, int cell)
    {
      if (!IsTurnOf(playerId) || !IsFree(cell))
        return false;
      _cells[cell] = (byte)CurrentSeat;
      NextTurn();
      return true;
    }

    /// <summary>
    /// Adds someone who joined during the match, whose turn comes last
    /// </summary>
    /// <param name="playerId">The id of the player</param>
    /// <param name="name">The name of the player</param>
    public void AddPlayer(int playerId, string name)
    {
      if (IsRunning && _seats.Count < MaxSeats)
        _seats.Add(new ZoneSeat(playerId, name, true));
    }

    /// <summary>
    /// Takes a player out of the match, giving the turn to the next one if it was theirs
    /// </summary>
    /// <param name="playerId">The id of the player</param>
    public void RemovePlayer(int playerId)
    {
      var seat = _seats.FindIndex(x => x.IsPlaying && x.PlayerId == playerId);
      if (seat == -1)
        return;
      _seats[seat] = _seats[seat] with { IsPlaying = false };
      if (seat == CurrentSeat)
        NextTurn();
    }

    /// <summary>
    /// Counts the points of a seat
    /// </summary>
    /// <param name="seat">The number of the seat</param>
    public int GetScore(int seat)
    {
      var score = 0;
      for (var cell = 0; cell < _cells.Length; ++cell)
      {
        if (_cells[cell] != seat)
          continue;
        ++score;
        if (cell % Size > 0 && _cells[cell - 1] == seat) ++score;
        if (cell % Size < Size - 1 && _cells[cell + 1] == seat) ++score;
        if (cell >= Size && _cells[cell - Size] == seat) ++score;
        if (cell < _cells.Length - Size && _cells[cell + Size] == seat) ++score;
      }
      return score;
    }

    /// <summary>
    /// Gives the turn to the next player who is still there
    /// </summary>
    private void NextTurn()
    {
      for (var i = 1; i <= _seats.Count; ++i)
      {
        var seat = (CurrentSeat + i) % _seats.Count;
        if (_seats[seat].IsPlaying)
        {
          CurrentSeat = seat;
          return;
        }
      }
    }

    /// <summary>
    /// Creates a grid without zones
    /// </summary>
    private static byte[] NewCells() => Enumerable.Repeat(Empty, Size * Size).ToArray();
  }
}
