using BlueJay.Networking.Steam.Services;
using Steamworks;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// Steam's files through Facepunch.Steamworks
/// </summary>
internal sealed class FacepunchSteamCloudApi : ISteamCloudApi
{
  /// <inheritdoc />
  public bool IsEnabled => SteamRemoteStorage.IsCloudEnabled;

  /// <inheritdoc />
  public bool Write(string name, byte[] data) => SteamRemoteStorage.FileWrite(name, data);

  /// <inheritdoc />
  public byte[]? Read(string name) => SteamRemoteStorage.FileRead(name);

  /// <inheritdoc />
  public bool Exists(string name) => SteamRemoteStorage.FileExists(name);

  /// <inheritdoc />
  public bool Delete(string name) => SteamRemoteStorage.FileDelete(name);

  /// <inheritdoc />
  public IReadOnlyList<SteamCloudFile> GetFiles() => SteamRemoteStorage.Files
    .Select(x => new SteamCloudFile(x, SteamRemoteStorage.FileSize(x), SteamRemoteStorage.FileTime(x), SteamRemoteStorage.FilePersisted(x)))
    .ToArray();

  /// <inheritdoc />
  public SteamCloudQuota GetQuota() => new SteamCloudQuota(SteamRemoteStorage.QuotaBytes, SteamRemoteStorage.QuotaRemainingBytes);
}
