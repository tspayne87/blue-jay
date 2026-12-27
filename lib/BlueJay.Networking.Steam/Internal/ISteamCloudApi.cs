using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// Steam's files, only to be used while Steam is available. Facepunch's class is static, this lets tests replace it. The
/// members do what their namesakes on <see cref="ISteamCloud"/> do
/// </summary>
internal interface ISteamCloudApi
{
  /// <inheritdoc cref="ISteamCloud.IsEnabled" />
  bool IsEnabled { get; }

  /// <inheritdoc cref="ISteamCloud.Write" />
  bool Write(string name, byte[] data);

  /// <inheritdoc cref="ISteamCloud.Read" />
  byte[]? Read(string name);

  /// <inheritdoc cref="ISteamCloud.Exists" />
  bool Exists(string name);

  /// <inheritdoc cref="ISteamCloud.Delete" />
  bool Delete(string name);

  /// <inheritdoc cref="ISteamCloud.GetFiles" />
  IReadOnlyList<SteamCloudFile> GetFiles();

  /// <inheritdoc cref="ISteamCloud.GetQuota" />
  SteamCloudQuota GetQuota();
}
