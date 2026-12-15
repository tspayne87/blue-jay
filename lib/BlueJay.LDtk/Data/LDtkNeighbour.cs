namespace BlueJay.LDtk.Data;

/// <summary>
/// A level next to another
/// </summary>
/// <param name="Direction">The side it is on: n, s, e, w, ne, nw, se, sw, &lt; (below), &gt; (above) or o (overlapping)</param>
/// <param name="LevelIid">The neighbour's unique id, see <see cref="ILDtkWorld.GetLevelByIid"/></param>
public readonly record struct LDtkNeighbour(string Direction, string LevelIid);
