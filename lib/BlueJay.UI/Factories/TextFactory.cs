using BlueJay.Component.System.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.UI.Factories
{
  /// <summary>
  /// Factory to create text elements
  /// </summary>
  public static class TextFactory
  {
    /// <summary>
    /// Method is meant to create a text element
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <param name="text">The text to show</param>
    /// <param name="style">The style of the text</param>
    /// <param name="parent">The parent of the text</param>
    /// <returns>Will return the text entity</returns>
    public static IEntity AddText(this IServiceProvider provider, string text, Style? style = null, IEntity? parent = null)
      => provider.GetRequiredService<IUIEntityFactory>().AddText(text, style, parent);

    /// <summary>
    /// Method is meant to turn an entity that was already created into a text element
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <param name="entity">The entity that should become the text element</param>
    /// <param name="text">The text to show</param>
    /// <param name="style">The style of the text</param>
    /// <param name="parent">The parent of the text</param>
    /// <returns>Will return the text entity</returns>
    public static IEntity AddText(this IServiceProvider provider, IEntity entity, string text, Style? style = null, IEntity? parent = null)
      => provider.GetRequiredService<IUIEntityFactory>().AddText(entity, text, style, parent);
  }
}
