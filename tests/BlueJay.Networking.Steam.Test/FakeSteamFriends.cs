using BlueJay.Networking.Steam.Internal;
using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Stands in for Steam's friends, avatars are answered by the test through <see cref="Avatars"/>
/// </summary>
internal sealed class FakeSteamFriends : ISteamFriendsApi
{
  public static readonly SteamFriend Robin = new(new SteamUserId(7), "Robin", SteamFriendStatus.Online, true, false);

  public readonly List<TaskCompletionSource<SteamAvatarImage?>> Avatars = new();
  public readonly List<string> Opened = new();
  public readonly Dictionary<string, string> Presence = new();
  public int Calls;
  public bool Overlay = true;

  public bool IsOverlayAvailable => Call(Overlay);
  public IReadOnlyList<SteamFriend> GetFriends() => Call(new[] { Robin });
  public SteamFriend GetUser(SteamUserId userId) => Call(Robin with { Id = userId });

  public Task<SteamAvatarImage?> GetAvatarAsync(SteamUserId userId, SteamAvatarSize size)
  {
    Avatars.Add(new TaskCompletionSource<SteamAvatarImage?>());
    return Call(Avatars[^1].Task);
  }

  public bool SetRichPresence(string key, string value) => Call((Presence[key] = value) == value);
  public void ClearRichPresence() => Presence.Clear();
  public void OpenOverlay(SteamOverlayPage page) => Opened.Add(page.ToString());
  public void OpenOverlay(SteamUserId userId, SteamUserPage page) => Opened.Add($"{page} {userId}");
  public void OpenStore(uint appId) => Opened.Add($"store {appId}");
  public void OpenWebPage(string url) => Opened.Add(url);

  private T Call<T>(T result)
  {
    ++Calls;
    return result;
  }
}
