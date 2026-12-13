using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Core.Containers;
using BlueJay.Events.Interfaces;
using Microsoft.Xna.Framework.Graphics;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlueJay.Component.System.Test
{
  [Collection("KeyHelper Tests")]
  public class ServiceProviderTests
  {
    [Fact]
    public void AddEntity()
    {
      var layer = "Unit Tests";
      var weight = 0;
      var fonts = new Dictionary<string, SpriteFont>();
      var mockService = new Mock<IServiceProvider>();
      var mockLayers = new Mock<ILayers>();
      var mockEvents = new Mock<IEventQueue>();
      var entity = new Entity(mockEvents.Object);

      // The helpers go through the view's entity collection, which adds to the layers (the layers set Entity.Layer)
      mockService.Setup(x => x.GetService(typeof(IEntityCollection)))
        .Returns(new EntityCollection(mockEvents.Object, mockLayers.Object));

      var newEntity = mockService.Object.AddEntity(layer, weight);
      mockLayers.Verify(x => x.Add(newEntity, layer, weight));
      Assert.NotEqual(0, newEntity.Id);

      mockService.Object.AddEntity(entity, layer, weight);
      mockLayers.Verify(x => x.Add(entity, layer, weight));
    }

    [Fact]
    public void AddSpriteFont()
    {
      var fonts = new Dictionary<string, ISpriteFontContainer>();
      var mockService = new Mock<IServiceProvider>();
      var mockSpriteFont = new Mock<IFontCollection>();

      mockService.Setup(x => x.GetService(typeof(IFontCollection)))
        .Returns(mockSpriteFont.Object);
      mockSpriteFont.Setup(x => x.SpriteFonts)
        .Returns(fonts);

      mockService.Object.AddSpriteFont("Unit Test", null!);

      Assert.Contains("Unit Test", fonts);
      Assert.Null(fonts["Unit Test"]);
    }

    [Fact]
    public void AddTextureFont()
    {
      var fonts = new Dictionary<string, TextureFont>();
      var mockService = new Mock<IServiceProvider>();
      var mockSpriteFont = new Mock<IFontCollection>();

      mockService.Setup(x => x.GetService(typeof(IFontCollection)))
        .Returns(mockSpriteFont.Object);
      mockSpriteFont.Setup(x => x.TextureFonts)
        .Returns(fonts);

      mockService.Object.AddTextureFont("Unit Test", null!);

      Assert.Contains("Unit Test", fonts);
      Assert.Null(fonts["Unit Test"]);
    }
  }
}
