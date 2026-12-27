using BlueJay.Networking.Steam.Events;
using BlueJay.Networking.Steam.Internal;
using BlueJay.Networking.Steam.Services;
using Microsoft.Xna.Framework;

namespace BlueJay.Networking.Steam.Test;

/// <summary>
/// Tests for friends, avatars, rich presence and the overlay
/// </summary>
public class SteamFriendsTests : IDisposable
{
  private static readonly SteamUserId _robin = FakeSteamFriends.Robin.Id;

  private readonly SteamGame _game = new SteamGame();
  private readonly FirstView _view;
  private FakeSteamFriends Steam => _game.Friends;
  private ISteamFriends Friends => _view.Friends;

  public SteamFriendsTests() => _view = _game.Root.SetStartView<FirstView>();

  public void Dispose() => _game.Dispose();

  /// <summary>
  /// A white pixel and a half transparent red one
  /// </summary>
  private static SteamAvatarImage Image() => new(2, 1, [255, 255, 255, 255, 255, 0, 0, 128]);

  [Fact]
  public void FriendsAndUsersCanBeRead()
  {
    Assert.Equal(FakeSteamFriends.Robin, Assert.Single(Friends.GetFriends()));
    Assert.Equal("Robin", Friends.GetUser(_robin)!.Name);
    Assert.Null(Friends.GetUser(default));
  }

  [Fact]
  public void CallbacksBecomeEvents()
  {
    _game.Client.Waiting.Enqueue(x => x.RaiseEvent(new SteamFriendChangedEvent(FakeSteamFriends.Robin)));
    _game.Client.Waiting.Enqueue(x => x.RaiseEvent(new SteamJoinRequestedEvent(_robin, "room 5")));
    _game.Frames();

    Assert.Collection(_view.Events,
      x => Assert.Same(FakeSteamFriends.Robin, Assert.IsType<SteamFriendChangedEvent>(x).Friend),
      x => Assert.Equal("room 5", Assert.IsType<SteamJoinRequestedEvent>(x).Connect));
  }

  [Fact]
  public void AvatarIsMadeOnTheGameThreadWithAlphaMultipliedIn()
  {
    Assert.True(Friends.RequestAvatar(_robin));
    var thread = new Thread(() => Steam.Avatars[0].SetResult(Image()));
    thread.Start();
    thread.Join();
    Assert.Empty(_game.Graphics.Textures);
    _game.Frames();

    var texture = Assert.Single(_game.Graphics.Textures);
    Assert.Equal(Environment.CurrentManagedThreadId, texture.CreatedOn);
    Assert.Equal((2, 1), (texture.Width, texture.Height));
    Assert.Equal([Color.White, new Color(128, 0, 0, 128)], texture.Pixels);

    var evt = Assert.IsType<SteamAvatarLoadedEvent>(Assert.Single(_view.Events));
    Assert.True(evt.Success);
    Assert.Same(texture, evt.Texture);
    Assert.Equal((_robin, SteamAvatarSize.Medium), (evt.UserId, evt.Size));
    Assert.Same(texture, Friends.GetAvatar(_robin));
    Assert.Null(Friends.GetAvatar(_robin, SteamAvatarSize.Large));
  }

  [Fact]
  public void AvatarIsLoadedOnceAndAnsweredEveryTimeAfter()
  {
    Friends.RequestAvatar(_robin);
    Assert.True(Friends.RequestAvatar(_robin));
    Steam.Avatars[0].SetResult(Image());
    _game.Frames();
    Assert.True(Friends.RequestAvatar(_robin));
    _game.Frames();

    Assert.Single(Steam.Avatars);
    Assert.Single(_game.Graphics.Textures);
    Assert.Equal(2, _view.Events.Count);

    Friends.RequestAvatar(_robin, SteamAvatarSize.Large);
    Assert.Equal(2, Steam.Avatars.Count);
  }

  [Fact]
  public void MissingAvatarIsReportedAndCanBeAskedForAgain()
  {
    Friends.RequestAvatar(_robin);
    Steam.Avatars[0].SetResult(null);
    _game.Frames();

    Assert.False(Assert.IsType<SteamAvatarLoadedEvent>(Assert.Single(_view.Events)).Success);
    Assert.Null(Friends.GetAvatar(_robin));
    Friends.RequestAvatar(_robin);
    Assert.Equal(2, Steam.Avatars.Count);
  }

  [Fact]
  public void AvatarsAreDisposedWithTheirView()
  {
    Friends.RequestAvatar(_robin);
    Friends.RequestAvatar(_robin, SteamAvatarSize.Small);
    Steam.Avatars[0].SetResult(Image());
    _game.Frames();

    _game.Root.SetStartView<SecondView>();
    _view.Dispose();
    Assert.Equal(1, Assert.Single(_game.Graphics.Textures).Disposes);

    // The one still loading must not make a texture nobody disposes
    Steam.Avatars[1].SetResult(Image());
    _game.Frames();
    Assert.Single(_game.Graphics.Textures);
  }

  [Fact]
  public void ClosingSteamFailsLoadingAvatarsAndKeepsLoadedOnes()
  {
    Friends.RequestAvatar(_robin);
    Steam.Avatars[0].SetResult(Image());
    _game.Frames();
    Friends.RequestAvatar(_robin, SteamAvatarSize.Large);
    _view.Events.Clear();
    _game.Client.Waiting.Enqueue(x => x.RaiseClosed());
    _game.Frames();

    Assert.False(Assert.Single(_view.Events.OfType<SteamAvatarLoadedEvent>()).Success);
    Assert.NotNull(Friends.GetAvatar(_robin));
    Assert.False(Friends.RequestAvatar(_robin));
  }

  [Fact]
  public void OverlayOpensOnlyWhenAvailable()
  {
    Assert.True(Friends.OpenOverlay(SteamOverlayPage.Achievements));
    Assert.True(Friends.OpenOverlay(_robin, SteamUserPage.Chat));
    Assert.True(Friends.OpenStore(480));
    Assert.True(Friends.OpenWebPage("https://example.com"));
    Assert.False(Friends.OpenOverlay(default, SteamUserPage.Chat));
    Assert.Equal(["Achievements", "Chat 7", "store 480", "https://example.com"], Steam.Opened);

    Steam.Overlay = false;
    Assert.False(Friends.IsOverlayAvailable);
    Assert.False(Friends.OpenOverlay(SteamOverlayPage.Friends));
    Assert.Equal(4, Steam.Opened.Count);
  }

  [Fact]
  public void RichPresenceIsPassedOn()
  {
    Assert.True(Friends.SetRichPresence("connect", "room 5"));
    Assert.Equal("room 5", Steam.Presence["connect"]);
    Assert.True(Friends.ClearRichPresence());
    Assert.Empty(Steam.Presence);
  }

  [Fact]
  public void NothingReachesSteamWithoutAConnection()
  {
    _game.Session.Dispose();

    Assert.Empty(Friends.GetFriends());
    Assert.Null(Friends.GetUser(_robin));
    Assert.False(Friends.IsOverlayAvailable || Friends.RequestAvatar(_robin) || Friends.SetRichPresence("a", "b")
      || Friends.ClearRichPresence() || Friends.OpenOverlay(SteamOverlayPage.Friends) || Friends.OpenStore(480)
      || Friends.OpenOverlay(_robin, SteamUserPage.Profile) || Friends.OpenWebPage("https://example.com"));
    Assert.Equal(0, Steam.Calls);
    Assert.Empty(Steam.Opened);
  }
}
