using BlueJay.Common.Addons;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Container;
using BlueJay.UI.Addons;
using BlueJay.UI.Layout;
using BlueJay.UI.Services;
using BlueJay.Utils;

namespace BlueJay.UI.Factories
{
  /// <summary>
  /// Creates and removes the UI elements of a view
  /// </summary>
  internal class UIEntityFactory : IUIEntityFactory
  {
    /// <summary>
    /// The weight of the UI layer
    /// </summary>
    private const int LayerWeight = 15;

    /// <summary>
    /// Creates the entities and adds them to the UI layer
    /// </summary>
    private readonly IEntityCollection _entities;

    /// <summary>
    /// Holds the focused element and pointer capture, cleared when their element is removed
    /// </summary>
    private readonly UIService _ui;

    /// <summary>
    /// The view's layout, told to forget removed elements so they stop drawing at once
    /// </summary>
    private readonly UILayoutService _layout;

    /// <summary>
    /// Loads the textures of image and sprite elements
    /// </summary>
    private readonly IContentManagerContainer _content;

    /// <summary>
    /// Constructor meant to inject the services the elements need
    /// </summary>
    /// <param name="entities">Creates the entities and adds them to the UI layer</param>
    /// <param name="ui">Holds the focused element and pointer capture</param>
    /// <param name="layout">The view's layout</param>
    /// <param name="content">Loads the textures of image and sprite elements</param>
    public UIEntityFactory(IEntityCollection entities, UIService ui, UILayoutService layout, IContentManagerContainer content)
    {
      _entities = entities;
      _ui = ui;
      _layout = layout;
      _content = content;
    }

    /// <inheritdoc />
    public IEntity AddUIEntity(IEntity? parent = null)
      => AddUIEntity(_entities.Create(), parent);

    /// <inheritdoc />
    public IEntity AddUIEntity(IEntity entity, IEntity? parent = null)
    {
      _entities.Add(entity, UIStatic.LayerName, LayerWeight);

      // Add this item as a child to the parent
      if (parent != null)
      {
        var la = parent.GetAddon<LineageAddon>();
        la.Children.Add(entity);
        parent.Update(la);
      }

      entity.Add(new LineageAddon(parent));
      entity.Add(new LayoutAddon());

      // Now that it is linked, only the tree it joined needs a layout
      _layout.RequestLayout(entity);
      return entity;
    }

    /// <inheritdoc />
    public IEntity AddContainer(Style? style = null, ChildStyle? hoverStyle = null, IEntity? parent = null)
      => UIFactoryHelper.AddUIAddons(AddUIEntity(parent), parent, style, hoverStyle);

    /// <inheritdoc />
    public IEntity AddContainer(IEntity entity, Style? style = null, ChildStyle? hoverStyle = null, IEntity? parent = null)
      => UIFactoryHelper.AddUIAddons(AddUIEntity(entity, parent), parent, style, hoverStyle);

    /// <inheritdoc />
    public IEntity AddText(string text, Style? style = null, IEntity? parent = null)
      => AddText(_entities.Create(), text, style, parent);

    /// <inheritdoc />
    public IEntity AddText(IEntity entity, string text, Style? style = null, IEntity? parent = null)
    {
      UIFactoryHelper.AddUIAddons(AddUIEntity(entity, parent), parent, style, null);
      entity.Add(new TextAddon(text));
      return entity;
    }

    /// <inheritdoc />
    public IEntity AddUITexture(UITextureOptions options, Style? style = null, IEntity? parent = null)
    {
      var texture = _content.Load<ITexture2DContainer>(options.AssetName);
      var columns = Math.Max(options.Columns ?? 1, 1);
      var rows = Math.Max(options.Rows ?? 1, 1);

      // Work on a copy so the caller's style is left alone, and size the element to one frame of the sheet
      style = UIFactoryHelper.Copy(style);
      style.Width = texture.Width / columns;
      style.Height = texture.Height / rows;
      style.NinePatch = null;
      style.BackgroundColor = null;

      var entity = UIFactoryHelper.AddUIAddons(AddUIEntity(parent), parent, style, null, texture);
      entity.Add(new FrameAddon(options.FrameCount ?? 1, options.FrameTickAmount ?? 0, options.Frame ?? 0, options.StartingFrame));
      entity.Add(new SpriteSheetAddon(columns, rows));
      return entity;
    }

    /// <inheritdoc />
    public void SetText(IEntity entity, string text)
    {
      var ta = entity.GetAddon<TextAddon>();
      if (ta.Text == text)
        return;

      ta.Text = text;
      entity.Update(ta);
      _layout.RequestTextUpdate(entity);
    }

    /// <inheritdoc />
    public void RemoveUIEntity(IEntity entity)
    {
      if (entity.Contains<LineageAddon>())
      {
        var la = entity.GetAddon<LineageAddon>();

        // Copy the children since each child removes itself from this list
        foreach (var child in la.Children.ToArray())
          RemoveUIEntity(child);

        if (la.Parent != null && la.Parent.Contains<LineageAddon>())
        {
          var pla = la.Parent.GetAddon<LineageAddon>();
          pla.Children.Remove(entity);
          la.Parent.Update(pla);
        }
      }

      // The UI makes no textures of its own, images and sprites belong to the content so they are not disposed here

      if (_ui.FocusedEntity == entity)
        _ui.FocusedEntity = null;
      if (_ui.PointerCapture == entity)
        _ui.ReleasePointerCapture();

      // Stop drawing and hit testing it right away, the next layout would drop it anyway
      _layout.Forget(entity);

      _entities.Remove(entity);
    }
  }
}
