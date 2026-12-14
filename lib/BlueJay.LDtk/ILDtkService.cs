using BlueJay.LDtk.Data;

namespace BlueJay.LDtk;

/// <summary>
/// Loads LDtk projects built by the BlueJay LDtk content pipeline
/// </summary>
public interface ILDtkService
{
  /// <summary>
  /// Loads a project and queues an <see cref="Events.LDtkLoadWorldEvent"/>, <see cref="Events.LDtkLoadLevelEvent"/>,
  /// <see cref="Events.LDtkLoadLayerEvent"/> and <see cref="Events.LDtkLoadEntityEvent"/> for everything in it. Layers
  /// are sent bottom layer first
  /// </summary>
  /// <param name="assetName">The content asset name of the project, paths in it are relative to its folder</param>
  /// <returns>Will return the worlds of the project. A project that does not use multiple worlds has one</returns>
  IReadOnlyList<ILDtkWorld> LoadFile(string assetName);
}
