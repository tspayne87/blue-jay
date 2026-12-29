using System.Collections.Generic;
using System.IO;
using System.Linq;
using BlueJay.Networking;

namespace BlueJay.Shared.Games.Zones.Messages
{
  /// <summary>
  /// The whole match. The host sends it to start one, to a player who joins during one, and to everyone after becoming the host
  /// </summary>
  /// <param name="Seats">The players in the order of their turns</param>
  /// <param name="Cells">The seat each cell belongs to</param>
  /// <param name="CurrentSeat">The seat whose turn it is</param>
  public sealed record MatchState(IReadOnlyList<ZoneSeat> Seats, byte[] Cells, byte CurrentSeat) : INetworkMessage<MatchState>
  {
    /// <inheritdoc />
    public void Write(NetworkWriter writer)
    {
      writer.Write((byte)Seats.Count);
      foreach (var seat in Seats)
      {
        writer.Write(seat.PlayerId);
        writer.Write(seat.Name);
        writer.Write(seat.IsPlaying);
      }
      writer.Write(Cells);
      writer.Write(CurrentSeat);
    }

    /// <summary>
    /// Reads the match. What makes no sense throws, so it is reported here instead of breaking the game later
    /// </summary>
    public static MatchState Read(NetworkReader reader)
    {
      var seats = new ZoneSeat[reader.ReadByte()];
      for (var i = 0; i < seats.Length; ++i)
        seats[i] = new ZoneSeat(reader.ReadInt32(), reader.ReadString(), reader.ReadBoolean());
      var state = new MatchState(seats, reader.ReadBytes(), reader.ReadByte());

      if (seats.Length == 0 || seats.Length > ZoneMatch.MaxSeats || state.CurrentSeat >= seats.Length
        || state.Cells.Length != ZoneMatch.Size * ZoneMatch.Size || state.Cells.Any(x => x != ZoneMatch.Empty && x >= seats.Length))
        throw new InvalidDataException("The match makes no sense");
      return state;
    }
  }
}
