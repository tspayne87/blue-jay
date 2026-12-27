using System.Diagnostics.CodeAnalysis;
using BlueJay.Core.Container;
using BlueJay.Networking.Steam.Services;

namespace BlueJay.Networking.Steam.Events;

/// <summary>
/// Sent when a request for an avatar ended, see <see cref="ISteamFriends.RequestAvatar"/>
/// </summary>
/// <param name="userId">The user the avatar is of</param>
/// <param name="size">The size that was asked for</param>
/// <param name="texture">The avatar, null when it could not be loaded</param>
public sealed class SteamAvatarLoadedEvent(SteamUserId userId, SteamAvatarSize size, ITexture2DContainer? texture)
{
  /// <summary>
  /// If the avatar was loaded, false for users without one
  /// </summary>
  [MemberNotNullWhen(true, nameof(Texture))]
  public bool Success => Texture != null;

  /// <summary>
  /// The user the avatar is of
  /// </summary>
  public SteamUserId UserId { get; } = userId;

  /// <summary>
  /// The size that was asked for
  /// </summary>
  public SteamAvatarSize Size { get; } = size;

  /// <summary>
  /// The avatar, null when it could not be loaded. It is disposed with the view, so do not dispose it or use it in another view
  /// </summary>
  public ITexture2DContainer? Texture { get; } = texture;
}
