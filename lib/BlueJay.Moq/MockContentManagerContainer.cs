using BlueJay.Utils;

namespace BlueJay.Moq
{
  /// <summary>
  /// Content manager for tests that returns the assets registered with <see cref="Add{T}(string, T)"/>
  /// </summary>
  public class MockContentManagerContainer : IContentManagerContainer
  {
    /// <summary>
    /// The registered assets by name
    /// </summary>
    private readonly Dictionary<string, object?> _assets = new Dictionary<string, object?>();

    /// <summary>
    /// Registers an asset so that loading it by name returns the given value
    /// </summary>
    /// <typeparam name="T">The asset type</typeparam>
    /// <param name="assetName">The name the asset is loaded with</param>
    /// <param name="asset">The value to return when the asset is loaded</param>
    /// <returns>Will return this content manager for chaining</returns>
    public MockContentManagerContainer Add<T>(string assetName, T asset)
    {
      _assets[assetName] = asset;
      return this;
    }

    /// <inheritdoc />
    /// <remarks>An asset that was not registered returns <c>default(T)</c>, matching the previous mock behavior.</remarks>
    public T Load<T>(string assetName)
      => _assets.TryGetValue(assetName, out var asset) && asset is T typed ? typed : default!;
  }
}
