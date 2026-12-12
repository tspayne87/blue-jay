using BlueJay.Component.System;
using BlueJay.Component.System.Events;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events;
using BlueJay.Common.Events.Keyboard;
using BlueJay.Common.Events.Mouse;
using BlueJay.Common.Events.Touch;
using BlueJay.Common.Systems;
using BlueJay.UI.Addons;
using BlueJay.UI.Events.EventListeners;
using BlueJay.UI.Layout;
using BlueJay.UI.Rendering;
using BlueJay.UI.Services;
using BlueJay.UI.Systems;
using BlueJay.Common.Events;
using BlueJay.UI.Events;
using Microsoft.Extensions.DependencyInjection;
using System.Text;
using Microsoft.Xna.Framework;
using BlueJay.Common.Addons;

namespace BlueJay.UI
{
  /// <summary>
  /// Service provider extensions to add in extra functionallity to the provider to add in entities and systems
  /// </summary>
  public static class ServiceProviderExtensions
  {
    /// <summary>
    /// Method is meant to add a ui entity to the entity collection and use DI to build out the object so that
    /// services and other DI components can be injected properly into the class
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <returns>Will return the entity that was created and added to the collection</returns>
    public static IEntity AddUIEntity(this IServiceProvider provider, IEntity? parent = null)
    {
      var entity = provider.AddEntity(UIStatic.LayerName, 15);

      // Add this item as a child to the parent
      if (parent != null)
      {
        var la = parent.GetAddon<LineageAddon>();
        la.Children.Add(entity);
        parent.Update(la);
      }

      entity.Add(new LineageAddon(parent));
      entity.Add(new LayoutAddon());
      return entity;
    }

    /// <summary>
    /// Method is meant to add a ui entity to the entity collection and use DI to build out the object so that
    /// services and other DI components can be injected properly into the class
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <param name="entity">The current created entity we need to add</param>
    /// <returns></returns>
    public static IEntity AddUIEntity(this IServiceProvider provider, IEntity entity, IEntity? parent = null)
    {
      provider.AddEntity(entity, UIStatic.LayerName, 15);

      // Add this item as a child to the parent
      if (parent != null)
      {
        var la = parent.GetAddon<LineageAddon>();
        la.Children.Add(entity);
        parent.Update(la);
      }

      entity.Add(new LineageAddon(parent));
      entity.Add(new LayoutAddon());
      return entity;
    }

    /// <summary>
    /// Method is meant to remove a ui entity and all of its children, detaching it from its parent's lineage,
    /// clearing focus if it was focused and disposing any texture the UI generated for it
    /// </summary>
    /// <remarks>
    /// Textures loaded from content (UI textures and sprites) are left alone, the content manager owns those
    /// </remarks>
    /// <param name="provider">The service provider we will use to find the collection</param>
    /// <param name="entity">The ui entity we want to remove</param>
    public static void RemoveUIEntity(this IServiceProvider provider, IEntity entity)
    {
      if (entity.Contains<LineageAddon>())
      {
        var la = entity.GetAddon<LineageAddon>();

        // Copy the children since each child removes itself from this list
        foreach (var child in la.Children.ToArray())
          provider.RemoveUIEntity(child);

        if (la.Parent != null && la.Parent.Contains<LineageAddon>())
        {
          var pla = la.Parent.GetAddon<LineageAddon>();
          pla.Children.Remove(entity);
          la.Parent.Update(pla);
        }
      }

      // Only dispose textures that the UI generated itself: text textures and cached nine patch backgrounds
      if (entity.Contains<TextAddon, TextureAddon>())
      {
        var ta = entity.GetAddon<TextureAddon>();
        if (ta.Texture != null)
        {
          ta.Texture.Dispose();
          ta.Texture = null;
          entity.Update(ta);
        }
      }

      if (entity.TryGetAddon<LayoutAddon>(out var layout) && layout.Background != null)
      {
        layout.DisposeBackground();
        entity.Update(layout);
      }

      var service = provider.GetService<UIService>();
      if (service != null && service.FocusedEntity == entity)
        service.FocusedEntity = null;
      if (service != null && service.PointerCapture == entity)
        service.ReleasePointerCapture();

      // Stop drawing and hit testing it right away, the next layout would drop it anyway
      provider.GetService<UILayoutService>()?.Forget(entity);

      provider.RemoveEntity(entity);
    }

    /// <summary>
    /// Method is meant to add all the UI systems in their correct orders
    /// </summary>
    /// <remarks>
    /// Requires <see cref="ServiceCollectionExtensions.AddUI"/> to have been called on the service collection
    /// </remarks>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <returns>Will return the entity that was created and added to the collection</returns>
    public static IServiceProvider AddUISystems(this IServiceProvider provider)
    {
      // Add Component systems
      provider.AddSystem<ViewportSystem>();
      provider.AddSystem<FrameUpdateSystem>();
      provider.AddEventListener<ViewportChangeEventListener, ViewportChangeEvent>();

      return provider.AddUILayout();
    }

    /// <summary>
    /// Adds the layout system and the listener that turns UIUpdateEvents into layout requests. Split out from
    /// <see cref="AddUISystems"/> so layout can run without the viewport system, which needs a real graphics device
    /// </summary>
    /// <remarks>
    /// The layout service and texture renderer come from DI, so <see cref="ServiceCollectionExtensions.AddUI"/> has to be
    /// called on the service collection first
    /// </remarks>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <returns>Will return the service provider for chaining</returns>
    internal static IServiceProvider AddUILayout(this IServiceProvider provider)
    {
      provider.AddSystem<UILayoutSystem>();
      provider.AddEventListener<UILayoutRequestEventListener, UIUpdateEvent>();

      // Adding, removing, showing and hiding UI entities request a layout, so layout never has to look for changes
      provider.AddEventListener<UILayerChangeEventListener, LayerChangeEvent>();
      provider.AddEventListener<UIActiveChangeEventListener, ActiveChangeEvent>();
      return provider;
    }

    /// <summary>
    /// Method is meant to add in mouse support for UI elements
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <returns>Will return the entity that was created and added to the collection</returns>
    public static IServiceProvider AddUIMouseSupport(this IServiceProvider provider)
    {
      // Add the mouse system if it has not been added
      provider.AddSystem<MouseSystem>();

      // Add the event listener
      provider.AddEventListener<UIMouseMoveEventListener, MouseMoveEvent>();
      provider.AddEventListener<UIMouseDownEventListener, MouseDownEvent>();
      provider.AddEventListener<UIMouseUpEventListener, MouseUpEvent>();
      return provider;
    }

    /// <summary>
    /// Method is meant to add in keyboard support for UI elements
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <returns>Will return the entity that was created and added to the collection</returns>
    public static IServiceProvider AddUIKeyboardSupport(this IServiceProvider provider)
    {
      // Add the keyboard system if it has not been added
      provider.AddSystem<KeyboardSystem>();

      // Add the event listener
      provider.AddEventListener<UIKeyboardUpEventListener, KeyboardUpEvent>();
      return provider;
    }

    /// <summary>
    /// Method is meant to add in touch support for UI elements
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <returns>Will return the entity that was created and added to the collection</returns>
    public static IServiceProvider AddUITouchSupport(this IServiceProvider provider)
    {
      // Add the mouse system if it has not been added
      provider.AddSystem<TouchSystem>();

      // Add the event listener
      provider.AddEventListener<UITouchDownEventListener, TouchDownEvent>();
      provider.AddEventListener<UITouchMoveEventListener, TouchMoveEvent>();
      provider.AddEventListener<UITouchUpEventListener, TouchUpEvent>();
      return provider;
    }

    /// <summary>
    /// Method is meant to add in the UI Rendering systems
    /// </summary>
    /// <param name="provider">The service provider we will use to find the collection and build out the object with</param>
    /// <param name="addDebugRendering">If we want to include the debug rendering systems</param>
    /// <returns>Will return the service provider for chaining</returns>
    public static IServiceProvider AddUIRenderSystems(this IServiceProvider provider, bool addDebugRendering = false)
    {
      provider.AddSystem<UIRenderingSystem>();

      if (addDebugRendering)
        provider.AddSystem<DebugBoundingBoxSystem>();
      return provider;
    }

    /// <summary>
    /// Builds a string showing the tree of UI elements, one element per line indented by depth
    /// </summary>
    /// <param name="provider">The service provider we will use to find the UI entities</param>
    /// <param name="includeLayout">If each line should also show the position, grid position and bounds of the element</param>
    /// <returns>Will return the debug string, empty when there is no UI</returns>
    public static string GetUIDebugStructureString(this IServiceProvider provider, bool includeLayout = false)
    {
      var query = provider.GetRequiredService<IQuery<LineageAddon>>().WhereLayer(UIStatic.LayerName);
      var sb = new StringBuilder();

      foreach (var item in query)
      {
        var la = item.GetAddon<LineageAddon>();
        if (la.Parent == null)
          sb.AppendLine(item.PrintUIStructure(includeLayout));
      }
      return sb.ToString().Trim();
    }

    /// <summary>
    /// Finds the first UI entity that has no parent
    /// </summary>
    /// <param name="provider">The service provider we will use to find the UI entities</param>
    /// <returns>Will return the first root UI entity, null when there is no UI</returns>
    public static IEntity? GetFirstUIRootEntity(this IServiceProvider provider)
    {
      var query = provider.GetRequiredService<IQuery<LineageAddon>>()
        .WhereLayer(UIStatic.LayerName);

      foreach (var item in query)
      {
        var la = item.GetAddon<LineageAddon>();
        if (la.Parent == null)
          return item;
      }
      return null;
    }

    internal static string PrintUIStructure(this IEntity entity, bool includeLayout = false, int tab = 2, int indentAmount = 2, char tabChar = '-')
    {
      var sb = new StringBuilder();
      var la = entity.GetAddon<LineageAddon>();
      var ta = entity.GetAddon<TextAddon>();

      sb.Append(tabChar.Explode(tab));
      sb.Append(' ');

      if (includeLayout)
      {
        var grid = entity.TryGetAddon<LayoutAddon>(out var layout) ? layout.GridPosition : Point.Zero;
        var pa = entity.GetAddon<PositionAddon>();
        var ba = entity.GetAddon<BoundsAddon>();
        var line = entity.Contains<TextAddon>() ? $"Text: '{ta.Text}'" : "Container";
        line += $" | Position: {pa.Position} | Grid Position: {grid} | Bounds: {ba.Bounds}";
        sb.AppendLine(line);
      }
      else
      {
        sb.AppendLine(entity.Contains<TextAddon>() ? $"Text: {ta.Text}" : "Container");
      }

      foreach (var child in la.Children)
        sb.AppendLine(child.PrintUIStructure(includeLayout, tab + indentAmount, indentAmount, tabChar));
      return sb.ToString().Trim();
    }

    private static string Explode(this char ch, int amount)
    {
      var sb = new StringBuilder();
      for (var i = 0; i < amount; i++)
        sb.Append(ch);
      return sb.ToString();
    }
  }
}
