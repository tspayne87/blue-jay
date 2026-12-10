using BlueJay.Component.System;
using BlueJay.Component.System.Collections;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core.Containers;
using BlueJay.Core.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;

namespace BlueJay.Common.Systems
{
  /// <summary>
  /// FPS system is meant to print out on the screen the current FPS for the game
  /// </summary>
  public class FPSSystem : IDrawSystem, IUpdateSystem
  {
    /// <summary>
    /// The sprite batch to draw to the screen
    /// </summary>
    private readonly ISpriteBatchContainer _batch;

    /// <summary>
    /// The delta service that is meant to be updated every frame
    /// </summary>
    private readonly IDeltaService _deltaService;

    /// <summary>
    /// The collection of global fonts
    /// </summary>
    private readonly IFontCollection _fonts;

    /// <summary>
    /// The current font key
    /// </summary>
    private readonly string _fontKey;

    /// <summary>
    /// The current fps for the system
    /// </summary>
    private int _fps = 0;

    /// <summary>
    /// How many frames have been drawn since the last time the fps was measured
    /// </summary>
    private int _draws = 0;

    /// <summary>
    /// Milliseconds of game time that have passed in updates since the last draw
    /// </summary>
    private float _pendingTime = 0;

    /// <summary>
    /// Milliseconds of drawn game time since the last time the fps was measured
    /// </summary>
    private float _elapsed = 0;

    /// <summary>
    /// The text being drawn, only rebuilt when the fps changes so drawing does not allocate every frame
    /// </summary>
    private string _text = "fps: 0";

    /// <summary>
    /// Do not specify an entity and just use the based draw and update steps
    /// </summary>
    public AddonKey Key => AddonKey.None;

    /// <summary>
    /// The current layers that this system should be attached to
    /// </summary>
    public List<string> Layers => new List<string>();

    /// <summary>
    /// Constructor to build out the fps system
    /// </summary>
    /// <param name="batch">The delta service that is meant to be updated every frame</param>
    /// <param name="deltaService">The current delta that gets updated every frame</param>
    /// <param name="fontKey">The key for creating the font key</param>
    /// <param name="fonts">The fonts collection that we should look up sprite fonts</param>
    public FPSSystem(ISpriteBatchContainer batch, IDeltaService deltaService, IFontCollection fonts, string fontKey)
    {
      _batch = batch;
      _deltaService = deltaService;
      _fonts = fonts;
      _fontKey = fontKey;
    }

    /// <summary>
    /// Update event is meant to track how much game time passes before the next frame is drawn
    /// </summary>
    public void OnUpdate()
    {
      _pendingTime += _deltaService.Delta;
    }

    /// <summary>
    /// Draw event is meant to count the drawn frames each second and print the current fps to the screen
    /// </summary>
    /// <remarks>
    /// Frames are counted here rather than in <see cref="OnUpdate"/> because with a fixed time step the game can run
    /// several updates per drawn frame, or skip draws when it falls behind.
    /// </remarks>
    public void OnDraw()
    {
      ++_draws;
      _elapsed += _pendingTime;
      _pendingTime = 0;
      if (_elapsed >= 1000)
      {
        if (_draws != _fps)
        {
          _fps = _draws;
          _text = $"fps: {_fps}";
        }
        _draws = 0;
        _elapsed -= 1000;
      }

      _batch.Begin();
      _batch.DrawString(_fonts.SpriteFonts[_fontKey], _text, new Vector2(200, 10), Color.Black);
      _batch.End();
    }
  }
}
