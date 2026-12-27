namespace BlueJay.Networking.Steam.Internal;

/// <summary>
/// An avatar's pixels as Steam gives them
/// </summary>
/// <param name="Width">The width in pixels</param>
/// <param name="Height">The height in pixels</param>
/// <param name="Rgba">Four bytes per pixel, row by row, alpha not multiplied in</param>
internal sealed record SteamAvatarImage(int Width, int Height, byte[] Rgba);
