using BlueJay.Networking.Steam.Internal;
using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Stands in for the Steam Cloud, with space for 10 bytes
/// </summary>
internal sealed class FakeSteamCloud : ISteamCloudApi
{
  public const int Space = 10;
  public readonly Dictionary<string, byte[]> Files = new();
  public bool Enabled = true;
  public int Calls;

  private int Free => Space - Files.Values.Sum(x => x.Length);

  public bool IsEnabled => Call(Enabled);

  public bool Write(string name, byte[] data)
  {
    if (data.Length > Free + (Files.TryGetValue(name, out var old) ? old.Length : 0))
      return Call(false);
    Files[name] = data.ToArray();
    return Call(true);
  }

  public byte[]? Read(string name) => Call(Files.GetValueOrDefault(name));
  public bool Exists(string name) => Call(Files.ContainsKey(name));
  public bool Delete(string name) => Call(Files.Remove(name));
  public IReadOnlyList<SteamCloudFile> GetFiles()
    => Call(Files.Select(x => new SteamCloudFile(x.Key, x.Value.Length, DateTime.UnixEpoch, Enabled)).ToArray());
  public SteamCloudQuota GetQuota() => Call(new SteamCloudQuota(Space, (ulong)Free));

  private T Call<T>(T result)
  {
    ++Calls;
    return result;
  }
}
