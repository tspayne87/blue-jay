using BlueJay.Component.System.Interfaces;

namespace BlueJay.UI.Factories
{
  /// <summary>
  /// Creates and removes the UI elements of a view. The <c>IServiceProvider</c> extensions such as
  /// <c>AddContainer</c> and <c>RemoveUIEntity</c> go through it, classes should take it in their constructor instead
  /// </summary>
  public interface IUIEntityFactory
  {
    /// <summary>
    /// Adds an entity to the UI layer with the lineage and layout addons and attaches it to its parent
    /// </summary>
    /// <param name="parent">The parent element, null for a root</param>
    /// <returns>Will return the new entity</returns>
    IEntity AddUIEntity(IEntity? parent = null);

    /// <summary>
    /// Adds an entity that was already created to the UI layer with the lineage and layout addons and attaches it to
    /// its parent
    /// </summary>
    /// <param name="entity">The entity to add</param>
    /// <param name="parent">The parent element, null for a root</param>
    /// <returns>Will return the entity</returns>
    IEntity AddUIEntity(IEntity entity, IEntity? parent = null);

    /// <summary>
    /// Adds a container element
    /// </summary>
    /// <param name="style">The style of the container</param>
    /// <param name="hoverStyle">The style while the pointer is over it</param>
    /// <param name="parent">The parent element, null for a root</param>
    /// <returns>Will return the container entity</returns>
    IEntity AddContainer(Style? style = null, ChildStyle? hoverStyle = null, IEntity? parent = null);

    /// <summary>
    /// Adds an entity that was already created as a container element
    /// </summary>
    /// <param name="entity">The entity to add</param>
    /// <param name="style">The style of the container</param>
    /// <param name="hoverStyle">The style while the pointer is over it</param>
    /// <param name="parent">The parent element, null for a root</param>
    /// <returns>Will return the container entity</returns>
    IEntity AddContainer(IEntity entity, Style? style = null, ChildStyle? hoverStyle = null, IEntity? parent = null);

    /// <summary>
    /// Adds a text element
    /// </summary>
    /// <param name="text">The text to show</param>
    /// <param name="style">The style of the text</param>
    /// <param name="parent">The parent element, null for a root</param>
    /// <returns>Will return the text entity</returns>
    IEntity AddText(string text, Style? style = null, IEntity? parent = null);

    /// <summary>
    /// Adds an entity that was already created as a text element
    /// </summary>
    /// <param name="entity">The entity to add</param>
    /// <param name="text">The text to show</param>
    /// <param name="style">The style of the text</param>
    /// <param name="parent">The parent element, null for a root</param>
    /// <returns>Will return the text entity</returns>
    IEntity AddText(IEntity entity, string text, Style? style = null, IEntity? parent = null);

    /// <summary>
    /// Adds an image or sprite sheet element, sized to one frame of the texture
    /// </summary>
    /// <param name="options">The texture and frame options</param>
    /// <param name="style">The style of the element, its size, nine patch and background are replaced</param>
    /// <param name="parent">The parent element, null for a root</param>
    /// <returns>Will return the texture entity</returns>
    IEntity AddUITexture(UITextureOptions options, Style? style = null, IEntity? parent = null);

    /// <summary>
    /// Removes a UI element and all of its children, detaching it from its parent, clearing focus and pointer capture
    /// if it had them and disposing any background the UI made for it
    /// </summary>
    /// <remarks>
    /// Textures loaded from content (UI textures and sprites) are left alone, the content manager owns those
    /// </remarks>
    /// <param name="entity">The element to remove</param>
    void RemoveUIEntity(IEntity entity);

    /// <summary>
    /// Changes the text of a text element. When the new text keeps the element the same size (a counter or a score in a
    /// fixed or unchanged size box) only that text is refitted, nothing else is laid out again
    /// </summary>
    /// <param name="entity">The text element</param>
    /// <param name="text">The new text</param>
    void SetText(IEntity entity, string text);
  }
}
