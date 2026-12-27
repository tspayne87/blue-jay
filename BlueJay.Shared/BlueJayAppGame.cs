using BlueJay.LDtk;
using BlueJay.Shared.Games.Breakout;
using BlueJay.Shared.Views;
using BlueJay.Core;
using BlueJay.UI;
using BlueJay.UI.Component;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using BlueJay.Component.System;
using System;
using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using BlueJay.Utils;
#if STEAM
using BlueJay.Networking.Steam;
#endif

namespace BlueJay.Shared
{
  public class BlueJayAppGame : ComponentSystemGame
  {
#if STEAM
    /// <summary>
    /// The connection to Steam, owned by Program.cs
    /// </summary>
    private readonly SteamSession _steam;

    /// <summary>
    /// Constructor for the desktop app, the only one with Steam
    /// </summary>
    /// <param name="steam">The connection to Steam</param>
    public BlueJayAppGame(SteamSession steam)
      : this()
    {
      _steam = steam;
    }

    private BlueJayAppGame()
#else
    public BlueJayAppGame()
#endif
    {
      Content.RootDirectory = "Content";
      Window.AllowUserResizing = true;
      IsMouseVisible = true;
    }

    protected override void ConfigureServices(IServiceCollection serviceCollection)
    {
      // Add Framework Singletons
      serviceCollection.AddUI();
      serviceCollection.AddComponentUI();
      serviceCollection.AddBlueJayLDtk();
#if STEAM
      serviceCollection.AddBlueJaySteam(_steam);
#endif

      // Add Custom scoped items
      serviceCollection.AddScoped<BreakoutGameService>();
    }

    protected override void ConfigureProvider(IServiceProvider serviceProvider)
    {
      // Load Content Manager
      var contentManager = serviceProvider.GetRequiredService<IContentManagerContainer>();

      // Add Fonts
      serviceProvider.AddSpriteFont("Default", contentManager.Load<ISpriteFontContainer>("TestFont"));
      var fontTexture = contentManager.Load<ITexture2DContainer>("Bitmap-Font");
      serviceProvider.AddTextureFont("Default", new TextureFont(fontTexture, 3, 24));

      // Add Views
      serviceProvider.SetStartView<TitleView>();
    }
  }
}
