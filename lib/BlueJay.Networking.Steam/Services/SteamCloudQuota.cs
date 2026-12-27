namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// How much the player can keep for this game, the limit is set on the Steamworks site
/// </summary>
/// <param name="TotalBytes">The limit in bytes</param>
/// <param name="AvailableBytes">How much of it is free, in bytes</param>
public readonly record struct SteamCloudQuota(ulong TotalBytes, ulong AvailableBytes)
{
  /// <summary>
  /// How much of the limit is used, in bytes
  /// </summary>
  public ulong UsedBytes => TotalBytes > AvailableBytes ? TotalBytes - AvailableBytes : 0;
}
