namespace BlueJay.Networking.Connectors;

/// <summary>
/// For an <see cref="INetworkConnector"/> that can look for sessions to join
/// </summary>
public interface INetworkSearch
{
  /// <summary>
  /// Starts looking for sessions of the same <see cref="NetworkOptions.GameId"/> and <see cref="NetworkOptions.GameVersion"/> that can
  /// be joined, leaving out one hosted here. Called from the game thread, and not again before it is done
  /// </summary>
  /// <param name="found">Has to be called exactly once, from any thread, also when nothing was found</param>
  void Search(Action<IReadOnlyList<FoundSession>> found);
}
