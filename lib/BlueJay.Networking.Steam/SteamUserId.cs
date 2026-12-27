namespace BlueJay.Networking.Steam;

/// <summary>
/// Identifies a Steam user
/// </summary>
/// <param name="Value">The 64 bit Steam id, 0 for no user</param>
public readonly record struct SteamUserId(ulong Value)
{
  /// <summary>
  /// If this holds an id at all
  /// </summary>
  public bool IsValid => Value != 0;

  /// <inheritdoc />
  public override string ToString() => Value.ToString();
}
