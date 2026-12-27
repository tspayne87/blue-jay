using System.Text;
using BlueJay.Networking.Steam.Internal;

namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// Files in the Steam Cloud, does nothing while Steam is not available
/// </summary>
internal sealed class SteamCloud : ISteamCloud
{
  /// <summary>
  /// The connection to Steam
  /// </summary>
  private readonly ISteamSession _session;

  /// <summary>
  /// Steam's files
  /// </summary>
  private readonly ISteamCloudApi _cloud;

  /// <summary>
  /// Constructor to inject the connection and Steam's files
  /// </summary>
  /// <param name="session">The connection to Steam</param>
  /// <param name="cloud">Steam's files</param>
  public SteamCloud(ISteamSession session, ISteamCloudApi cloud)
  {
    _session = session;
    _cloud = cloud;
  }

  /// <inheritdoc />
  public bool IsEnabled => _session.IsReady && _cloud.IsEnabled;

  /// <inheritdoc />
  public bool Write(string name, byte[] data)
  {
    ArgumentNullException.ThrowIfNull(data);

    // An empty file could not be told apart from a missing one when reading it back
    return CanUse(name) && data.Length > 0 && _cloud.Write(name, data);
  }

  /// <inheritdoc />
  public bool WriteText(string name, string text)
  {
    ArgumentNullException.ThrowIfNull(text);
    return Write(name, Encoding.UTF8.GetBytes(text));
  }

  /// <inheritdoc />
  public byte[]? Read(string name) => CanUse(name) ? _cloud.Read(name) : null;

  /// <inheritdoc />
  public string? ReadText(string name) => Read(name) is { } data ? Encoding.UTF8.GetString(data) : null;

  /// <inheritdoc />
  public bool Exists(string name) => CanUse(name) && _cloud.Exists(name);

  /// <inheritdoc />
  public bool Delete(string name) => CanUse(name) && _cloud.Delete(name);

  /// <inheritdoc />
  public IReadOnlyList<SteamCloudFile> GetFiles() => _session.IsReady ? _cloud.GetFiles() : [];

  /// <inheritdoc />
  public SteamCloudQuota GetQuota() => _session.IsReady ? _cloud.GetQuota() : default;

  /// <summary>
  /// Checks a name and if Steam is available. A missing name is a mistake in the game, so it throws with or without Steam
  /// </summary>
  private bool CanUse(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return _session.IsReady;
  }
}
