namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// A file kept by <see cref="ISteamCloud"/>, as it was when it was read
/// </summary>
/// <param name="Name">The file's name</param>
/// <param name="Size">The size in bytes</param>
/// <param name="ChangedAt">When it was last written, in UTC</param>
/// <param name="IsInCloud">If Steam keeps it in the cloud, false when it is only on this computer</param>
public sealed record SteamCloudFile(string Name, int Size, DateTime ChangedAt, bool IsInCloud);
