# ISteamFriends Interface
Friends, avatars, rich presence and the overlay.

## Friends
A *SteamFriend* has an *Id*, *Name*, *Status*, *IsFriend* and *IsPlayingThisGame*. It does not change,
*SteamFriendChangedEvent* brings a new one.

```csharp
    IReadOnlyList<SteamFriend> GetFriends();
    SteamFriend? GetUser(SteamUserId userId);
```

## Avatars
*RequestAvatar* is answered by *SteamAvatarLoadedEvent*, after that *GetAvatar* returns it too. The texture belongs to the
view and is disposed with it, so do not dispose it yourself or use it in another view.

```csharp
    bool RequestAvatar(SteamUserId userId, SteamAvatarSize size = SteamAvatarSize.Medium);
    ITexture2DContainer? GetAvatar(SteamUserId userId, SteamAvatarSize size = SteamAvatarSize.Medium);
```

## Overlay
These return false when the overlay is not available, which includes about the first second after starting. The player can
open the overlay at any time, so pause the game on *SteamOverlayEvent*.

```csharp
    bool IsOverlayAvailable { get; }
    bool OpenOverlay(SteamOverlayPage page);
    bool OpenOverlay(SteamUserId userId, SteamUserPage page);
    bool OpenStore(uint appId);
    bool OpenWebPage(string url);
```

```csharp
  serviceProvider.AddEventListener<SteamOverlayEvent>(evt =>
  {
    game.IsPaused = evt.Active;
    return true;
  });
```

## Rich Presence
What friends see the player doing. Set the key *connect* to let friends join.

```csharp
    bool SetRichPresence(string key, string value);
    bool ClearRichPresence();
```

When the player joins a friend, *SteamJoinRequestedEvent* brings the friend's *connect* value.

::: warning
That value comes from another player's computer, check it before using it.
:::
