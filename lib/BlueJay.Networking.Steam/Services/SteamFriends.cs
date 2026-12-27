using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using BlueJay.Events.Interfaces;
using BlueJay.Networking.Steam.Events;
using BlueJay.Networking.Steam.Internal;
using Microsoft.Xna.Framework;

namespace BlueJay.Networking.Steam.Services;

/// <summary>
/// The player's friends for one view, does nothing while Steam is not available
/// </summary>
internal sealed class SteamFriends : ISteamFriends, IDisposable
{
  /// <summary>
  /// The connection to Steam
  /// </summary>
  private readonly ISteamSession _session;

  /// <summary>
  /// Steam's friends
  /// </summary>
  private readonly ISteamFriendsApi _friends;

  /// <summary>
  /// Makes the requests for avatars
  /// </summary>
  private readonly SteamRequests _requests;

  /// <summary>
  /// The event queue of the view, answers go to it
  /// </summary>
  private readonly IEventQueue _queue;

  /// <summary>
  /// Creates the avatar textures
  /// </summary>
  private readonly IGraphicsDeviceContainer _graphics;

  /// <summary>
  /// The avatars that were loaded or are loading, null while loading
  /// </summary>
  private readonly Dictionary<(SteamUserId, SteamAvatarSize), ITexture2DContainer?> _avatars = new();

  /// <summary>
  /// Constructor to inject everything the service works with
  /// </summary>
  /// <param name="session">The connection to Steam</param>
  /// <param name="friends">Steam's friends</param>
  /// <param name="requests">Makes the requests for avatars</param>
  /// <param name="queue">The event queue of the view</param>
  /// <param name="graphics">Creates the avatar textures</param>
  public SteamFriends(ISteamSession session, ISteamFriendsApi friends, SteamRequests requests, IEventQueue queue, IGraphicsDeviceContainer graphics)
  {
    _session = session;
    _friends = friends;
    _requests = requests;
    _queue = queue;
    _graphics = graphics;
  }

  /// <inheritdoc />
  public bool IsOverlayAvailable => _session.IsReady && _friends.IsOverlayAvailable;

  /// <inheritdoc />
  public IReadOnlyList<SteamFriend> GetFriends() => _session.IsReady ? _friends.GetFriends() : [];

  /// <inheritdoc />
  public SteamFriend? GetUser(SteamUserId userId) => _session.IsReady && userId.IsValid ? _friends.GetUser(userId) : null;

  /// <inheritdoc />
  public ITexture2DContainer? GetAvatar(SteamUserId userId, SteamAvatarSize size = SteamAvatarSize.Medium)
    => _avatars.GetValueOrDefault((userId, size));

  /// <inheritdoc />
  public bool RequestAvatar(SteamUserId userId, SteamAvatarSize size = SteamAvatarSize.Medium)
  {
    if (!_session.IsReady || !userId.IsValid)
      return false;

    if (_avatars.TryGetValue((userId, size), out var avatar))
    {
      if (avatar != null)
        _queue.DispatchEvent(new SteamAvatarLoadedEvent(userId, size, avatar));
      return true;
    }

    _avatars.Add((userId, size), null);
    return _requests.Run(
      () => _friends.GetAvatarAsync(userId, size),
      image => FinishAvatar(userId, size, image),
      () => FinishAvatar(userId, size, null));
  }

  /// <inheritdoc />
  public bool SetRichPresence(string key, string value)
  {
    ArgumentException.ThrowIfNullOrEmpty(key);
    ArgumentNullException.ThrowIfNull(value);
    return _session.IsReady && _friends.SetRichPresence(key, value);
  }

  /// <inheritdoc />
  public bool ClearRichPresence()
  {
    if (!_session.IsReady)
      return false;
    _friends.ClearRichPresence();
    return true;
  }

  /// <inheritdoc />
  public bool OpenOverlay(SteamOverlayPage page) => Open(() => _friends.OpenOverlay(page));

  /// <inheritdoc />
  public bool OpenOverlay(SteamUserId userId, SteamUserPage page) => userId.IsValid && Open(() => _friends.OpenOverlay(userId, page));

  /// <inheritdoc />
  public bool OpenStore(uint appId) => Open(() => _friends.OpenStore(appId));

  /// <inheritdoc />
  public bool OpenWebPage(string url)
  {
    ArgumentException.ThrowIfNullOrEmpty(url);
    return Open(() => _friends.OpenWebPage(url));
  }

  /// <summary>
  /// Disposes the avatars of the view
  /// </summary>
  public void Dispose()
  {
    foreach (var avatar in _avatars.Values)
      avatar?.Dispose();
    _avatars.Clear();
  }

  /// <summary>
  /// Opens the overlay if it is there, Steam ignores it silently otherwise
  /// </summary>
  private bool Open(Action open)
  {
    if (!IsOverlayAvailable)
      return false;
    open();
    return true;
  }

  /// <summary>
  /// Makes the texture of an avatar and tells the view. Always runs on the game thread
  /// </summary>
  private void FinishAvatar(SteamUserId userId, SteamAvatarSize size, SteamAvatarImage? image)
  {
    if (image == null)
    {
      // Forgotten so it can be asked for again
      _avatars.Remove((userId, size));
      _queue.DispatchEvent(new SteamAvatarLoadedEvent(userId, size, null));
      return;
    }

    // Sprites are drawn with the alpha multiplied in, like content textures, and Steam's images do not have that
    var pixels = new Color[image.Width * image.Height];
    for (var i = 0; i < pixels.Length; ++i)
      pixels[i] = Color.FromNonPremultiplied(image.Rgba[i * 4], image.Rgba[i * 4 + 1], image.Rgba[i * 4 + 2], image.Rgba[i * 4 + 3]);

    var texture = _graphics.CreateTexture2D(image.Width, image.Height);
    texture.SetData(pixels);
    _avatars[(userId, size)] = texture;
    _queue.DispatchEvent(new SteamAvatarLoadedEvent(userId, size, texture));
  }
}
