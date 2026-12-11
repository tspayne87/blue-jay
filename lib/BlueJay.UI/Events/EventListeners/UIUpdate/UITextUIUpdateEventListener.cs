using BlueJay.Common.Addons;
using BlueJay.Component.System;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Core.Containers;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.UI.Addons;
using Microsoft.Xna.Framework;
using BlueJay.UI.Rendering;

namespace BlueJay.UI.Events.EventListeners.UIUpdate
{
  internal class UITextUIUpdateEventListener : EventListener<UIUpdateEvent>
  {
    /// <summary>
    /// The renderer used to create the text textures
    /// </summary>
    private readonly IUITextureRenderer _renderer;

    /// <summary>
    /// The current layer of entities that we are working with
    /// </summary>
    private readonly IQuery _query;

    /// <summary>
    /// The global sprite font that should be used
    /// </summary>
    private readonly IFontCollection _fonts;

    /// <summary>
    /// Constructor to injection the layer collection into the listener
    /// </summary>
    /// <param name="renderer">The renderer used to create the text textures</param>
    /// <param name="fonts">The global sprite font that should be used</param>
    /// <param name="query">The current layer of entities that we are working with</param>
    public UITextUIUpdateEventListener(IUITextureRenderer renderer, IFontCollection fonts, IQuery query)
    {
      _renderer = renderer;
      _fonts = fonts;
      _query = query.WhereLayer(UIStatic.LayerName);
    }


    /// <summary>
    /// The event that we should be processing when it is triggered
    /// </summary>
    /// <param name="evt">The current event object that was triggered</param>
    public override void Process(IEvent<UIUpdateEvent> evt)
    {
      foreach (var entity in _query)
        ProcessEntity(entity);
    }

    /// <summary>
    /// Process method is meant to process the width for each entity
    /// </summary>
    /// <param name="entity">The entity we are processing</param>
    /// <param name="evt">The event that triggered the change to the UI</param>
    private void ProcessEntity(IEntity entity)
    {
      if (entity.MatchKey(KeyHelper.Create<TextAddon, StyleAddon>()))
      {
        var txt = entity.GetAddon<TextAddon>();
        var sa = entity.GetAddon<StyleAddon>();

        // A fixed Height or HeightPercentage has already been applied by this point, so only the
        // width has to be known before the text can be laid out and rendered
        if (sa.CalculatedBounds.Width > 0)
        {
          var ta = entity.GetAddon<TextureAddon>();
          var size = UITextRenderer.Fit(entity, ref txt, sa.CalculatedBounds.Width, _fonts);

          // Calculate the text height based on the bounds of the generated text when no height was given
          if (sa.CalculatedBounds.Height == 0 && txt.RenderText.Length > 0)
            sa.CalculatedBounds.Height = (int)Math.Ceiling(size.Y) + (sa.CurrentStyle.Padding?.TopBottom ?? 0);

          UITextRenderer.Render(_renderer, _fonts, entity, ref txt, ref ta, sa.CalculatedBounds.Width, sa.CalculatedBounds.Height);

          entity.Update(sa);
          entity.Update(txt);
          entity.Update(ta);
        }
      }
    }
  }
}
