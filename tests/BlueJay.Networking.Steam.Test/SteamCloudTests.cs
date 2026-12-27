using BlueJay.Networking.Steam.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Tests for files in the Steam Cloud
/// </summary>
public class SteamCloudTests : IDisposable
{
  private readonly SteamGame _game = new SteamGame();
  private readonly ISteamCloud _cloud;

  public SteamCloudTests() => _cloud = _game.Root.GetRequiredService<ISteamCloud>();

  public void Dispose() => _game.Dispose();

  [Fact]
  public void SaveCanBeReadBackAndReplaced()
  {
    Assert.True(_cloud.Write("save", [0, 1, 255]));
    Assert.Equal([0, 1, 255], _cloud.Read("save"));
    Assert.True(_cloud.Write("save", [2]));
    Assert.Equal([2], _cloud.Read("save"));
    Assert.True(_cloud.Exists("save"));
  }

  [Fact]
  public void TextKeepsEveryLetterAndAddsNoMark()
  {
    Assert.True(_cloud.WriteText("name", "Zoë 🐦"));
    Assert.Equal("Zoë 🐦", _cloud.ReadText("name"));
    Assert.Equal((byte)'Z', _game.Cloud.Files["name"][0]);
  }

  [Fact]
  public void WriteOverTheQuotaIsRefusedAndKeepsTheOldSave()
  {
    Assert.True(_cloud.Write("save", [1]));
    Assert.False(_cloud.Write("save", new byte[FakeSteamCloud.Space + 1]));
    Assert.Equal([1], _cloud.Read("save"));
  }

  [Fact]
  public void EmptyFilesAreRefused()
  {
    Assert.False(_cloud.Write("save", []));
    Assert.False(_cloud.WriteText("save", ""));
    Assert.False(_cloud.Exists("save"));
  }

  [Fact]
  public void MissingFileIsNull()
  {
    Assert.Null(_cloud.Read("missing"));
    Assert.Null(_cloud.ReadText("missing"));
    Assert.False(_cloud.Exists("missing"));
    Assert.False(_cloud.Delete("missing"));
  }

  [Fact]
  public void DeletedFileIsGone()
  {
    _cloud.Write("save", [1]);
    Assert.True(_cloud.Delete("save"));
    Assert.Null(_cloud.Read("save"));
    Assert.Empty(_cloud.GetFiles());
  }

  [Fact]
  public void FilesAndSpaceAreListed()
  {
    _cloud.Write("save", [1, 2, 3]);

    var file = Assert.Single(_cloud.GetFiles());
    Assert.Equal(("save", 3), (file.Name, file.Size));
    var quota = _cloud.GetQuota();
    Assert.Equal((10ul, 7ul, 3ul), (quota.TotalBytes, quota.AvailableBytes, quota.UsedBytes));
  }

  [Fact]
  public void FilesStillWorkWhenThePlayerTurnedTheCloudOff()
  {
    _game.Cloud.Enabled = false;
    Assert.False(_cloud.IsEnabled);
    Assert.True(_cloud.Write("save", [1]));
    Assert.False(Assert.Single(_cloud.GetFiles()).IsInCloud);
  }

  [Fact]
  public void NothingReachesSteamWithoutAConnection()
  {
    _game.Session.Dispose();

    Assert.False(_cloud.IsEnabled || _cloud.Write("save", [1]) || _cloud.WriteText("save", "a") || _cloud.Exists("save") || _cloud.Delete("save"));
    Assert.Null(_cloud.Read("save"));
    Assert.Null(_cloud.ReadText("save"));
    Assert.Empty(_cloud.GetFiles());
    Assert.Equal(default, _cloud.GetQuota());
    Assert.Equal(0, _game.Cloud.Calls);
  }

  [Fact]
  public void MistakesThrow()
  {
    Assert.Throws<ArgumentException>(() => _cloud.Write("", [1]));
    Assert.Throws<ArgumentException>(() => _cloud.Read(""));
    Assert.Throws<ArgumentNullException>(() => _cloud.Write("save", null!));
    Assert.Throws<ArgumentNullException>(() => _cloud.WriteText("save", null!));
  }
}
