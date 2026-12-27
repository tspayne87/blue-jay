using BlueJay.Networking.Steam.Internal;
using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Stands in for Steam's leaderboards. Only "Points" exists, the test answers uploads and downloads itself
/// </summary>
internal sealed class FakeSteamLeaderboards : ISteamLeaderboardsApi
{
  public static readonly SteamScore[] Scores = [new(1, new SteamUserId(7), 50), new(2, new SteamUserId(8), 40)];

  public readonly List<string> Asked = new();
  public readonly TaskCompletionSource<SteamScoreUpload?> Upload = new();
  public readonly TaskCompletionSource<SteamScore[]> Download = new();
  public int Total = 2;

  // A new object every time, like the handles Facepunch boxes
  public Task<object?> FindAsync(string name) => Ask($"find {name}", Task.FromResult<object?>(name == "Points" ? new object() : null));
  public Task<object?> FindOrCreateAsync(string name, SteamLeaderboardSort sort, SteamLeaderboardDisplay display)
    => Ask($"create {name} {sort} {display}", Task.FromResult<object?>(new object()));
  public int GetEntryCount(object leaderboard) => Total;
  public Task<SteamScoreUpload?> UploadAsync(object leaderboard, int score, bool keepBest) => Ask($"upload {score} {keepBest}", Upload.Task);
  public Task<SteamScore[]> DownloadTopAsync(object leaderboard, int count, int firstRank) => Ask($"top {count} {firstRank}", Download.Task);
  public Task<SteamScore[]> DownloadAroundPlayerAsync(object leaderboard, int above, int below) => Ask($"around {above} {below}", Download.Task);
  public Task<SteamScore[]> DownloadFriendsAsync(object leaderboard) => Ask("friends", Download.Task);

  private T Ask<T>(string what, T answer)
  {
    Asked.Add(what);
    return answer;
  }
}
