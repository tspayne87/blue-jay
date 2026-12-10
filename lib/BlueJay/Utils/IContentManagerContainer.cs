using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlueJay.Utils
{
  /// <summary>
  /// Wrapper around the content manager so content loading can be replaced in tests
  /// </summary>
  public interface IContentManagerContainer
  {
    /// <summary>
    /// Loads an asset that was built by the content pipeline
    /// </summary>
    /// <typeparam name="T">The type of asset</typeparam>
    /// <param name="assetName">The asset name, relative to the content folder and without an extension</param>
    /// <returns>Will return the loaded asset</returns>
    T Load<T>(string assetName);
  }
}
