using BlueJay;
using BlueJay.Common.Systems;
using BlueJay.Events;
using BlueJay.LDtk;
using BlueJay.LDtk.Events;
using BlueJay.LDtk.Systems;
using BlueJay.Shared.Components;
using BlueJay.Shared.Games.LDtk;
using BlueJay.Shared.Games.LDtk.EventListeners;
using BlueJay.UI;
using BlueJay.UI.Component;
using BlueJay.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using System;

namespace BlueJay.Shared.Views
{
  /// <summary>
  /// Loads the sample LDtk map and draws its level background and tile layers, with each map entity drawn as the tile
  /// LDtk shows for it. Layers hidden in LDtk are not drawn
  /// </summary>
  internal class LDtkView : View
  {
    protected override void ConfigureProvider(IServiceProvider serviceProvider)
    {
      serviceProvider.AddSystem<ViewportSystem>();
      serviceProvider.AddUISystems();
      serviceProvider.AddUIMouseSupport();
      serviceProvider.AddUIKeyboardSupport();
      serviceProvider.AddUITouchSupport();
      serviceProvider.AddUIComponentSystems();

      serviceProvider.AddSystem<ClearSystem>(Color.White);

      // The map's level backgrounds and tile layers are drawn first, its entities as textured entities on top, then the UI
      serviceProvider.AddSystem<LDtkRenderingSystem>();
      serviceProvider.AddSystem<RenderingSystem>();
      serviceProvider.AddUIRenderSystems();

      serviceProvider.AttachComponent<LayoutViewComponent>();

      // The loader queues an event for every layer and entity, these turn them into entities on the next update
      serviceProvider.AddEventListener<LDtkLevelEventListener, LDtkLoadLevelEvent>();
      serviceProvider.AddEventListener<LDtkLayerEventListener, LDtkLoadLayerEvent>();
      serviceProvider.AddEventListener<LDtkEntityEventListener, LDtkLoadEntityEvent>();
      serviceProvider.GetRequiredService<ILDtkService>().LoadFile(SampleMap.AssetName);
    }
  }
}
