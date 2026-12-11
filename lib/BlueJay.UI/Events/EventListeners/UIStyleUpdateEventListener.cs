using BlueJay.Common.Addons;
using BlueJay.Component.System;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Core.Containers;
using BlueJay.Events;
using BlueJay.Events.Interfaces;
using BlueJay.UI.Addons;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BlueJay.UI.Events.EventListeners
{
  /// <summary>
  /// Method is meant to build out the texture for the ninepatch
  /// </summary>
  internal class UIStyleUpdateEventListener : EventListener<StyleUpdateEvent>
  {
    /// <summary>
    /// The current graphic device we are working with
    /// </summary>
    private readonly GraphicsDevice _graphics;

    /// <summary>
    /// The sprite batch to draw to the screen
    /// </summary>
    private readonly ISpriteBatchContainer _batch;

    /// <summary>
    /// Constructor to build out the event listener to update the texture for the ninepatch
    /// </summary>
    /// <param name="graphics">The current graphic device we are working with</param>
    /// <param name="batch">The sprite batch to draw to the screen</param>
    public UIStyleUpdateEventListener(GraphicsDevice graphics, ISpriteBatchContainer batch, IFontCollection fonts)
    {
      _graphics = graphics;
      _batch = batch;
      _fonts = fonts;
    }

    /// <summary>
    /// The font collection used when text needs to be redrawn
    /// </summary>
    private readonly IFontCollection _fonts;

    /// <summary>
    /// Processor to update the ninepatch if the bounds changed for an entity
    /// </summary>
    /// <param name="evt">The event that triggered this listener</param>
    public override void Process(IEvent<StyleUpdateEvent> evt)
    {
      if (!evt.Data.Entity.MatchKey(KeyHelper.Create<TextAddon>()))
      {
        var sa = evt.Data.Entity.GetAddon<StyleAddon>();
        var ba = evt.Data.Entity.GetAddon<BoundsAddon>();
        var ta = evt.Data.Entity.GetAddon<TextureAddon>();

        if (sa.CurrentStyle.NinePatch == null && sa.CurrentStyle.BackgroundColor == null && ta.Texture != null && sa.StyleUpdates > 0)
        { // The background this listener generated was removed so the old texture should no longer be drawn,
          // StyleUpdates guards against disposing textures that came from content (UI textures and sprites)
          ta.Texture.Dispose();
          ta.Texture = null;
          evt.Data.Entity.Update(ta);
        }

        if (sa.CurrentStyle.NinePatch != null || sa.CurrentStyle.BackgroundColor != null)
        {
          ta.Texture?.Dispose();
          ta.Texture = null;

          if (ba.Bounds.Width > 0 && ba.Bounds.Height > 0)
          {
            // Create a render target and generate the ninepatch texture so we do not have todo this expensive operation
            // each frame of the game
            var target = new RenderTarget2D(_graphics, ba.Bounds.Width, ba.Bounds.Height);
            _graphics.SetRenderTarget(target);
            _graphics.Clear(Color.Transparent);
            _batch.Begin();
            if (sa.CurrentStyle.NinePatch != null)
            {
              _batch.DrawNinePatch(sa.CurrentStyle.NinePatch, ba.Bounds.Width, ba.Bounds.Height, Vector2.Zero, Color.White);
            }
            else if (sa.CurrentStyle.BackgroundColor != null)
            {
              _batch.DrawRectangle(ba.Bounds.Width, ba.Bounds.Height, Vector2.Zero, sa.CurrentStyle.BackgroundColor.Value);
            }
            _batch.End();
            _graphics.SetRenderTarget(null);

            sa.StyleUpdates++;
            ta.Texture = ((Texture2D)target).AsContainer();
          }

          evt.Data.Entity.Update(sa);
          evt.Data.Entity.Update(ta);
        }

        // Text inherits its color from its ancestors' current (hover aware) style, so redraw any text below this entity
        // whose resolved color no longer matches what it was rendered with
        if (evt.Data.HoverChanged)
          RedrawDescendantText(evt.Data.Entity);
      }
    }

    /// <summary>
    /// Walks the children of the entity and redraws any text whose resolved text color changed
    /// </summary>
    /// <param name="entity">The entity whose descendants should be checked</param>
    private void RedrawDescendantText(IEntity entity)
    {
      foreach (var child in entity.GetAddon<LineageAddon>().Children)
      {
        if (child.MatchKey(KeyHelper.Create<TextAddon>()))
        {
          var txt = child.GetAddon<TextAddon>();
          var color = child.GetStyle(x => x.TextColor) ?? Color.Black;
          if (txt.RenderColor != color)
          {
            var ba = child.GetAddon<BoundsAddon>();
            var ta = child.GetAddon<TextureAddon>();
            UITextRenderer.Render(_graphics, _batch, _fonts, child, ref txt, ref ta, ba.Bounds.Width, ba.Bounds.Height);
            child.Update(txt);
            child.Update(ta);
          }
        }

        RedrawDescendantText(child);
      }
    }
  }
}
