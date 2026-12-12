using BlueJay.Component.System.Collections;
using BlueJay.Component.System.Events;
using BlueJay.Component.System.Interfaces;
using BlueJay.Events.Interfaces;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlueJay.Component.System.Test.Collections
{
  [Collection("KeyHelper Tests")]
  public class LayerCollectionTests
  {
    [Fact]
    public void AddEntity()
    {
      var serviceMock = new Mock<IServiceProvider>();
      var eventMock = new Mock<IEventQueue>();

      serviceMock.Setup(x => x.GetService(typeof(IServiceProvider)))
        .Returns(serviceMock.Object);

      var layers = new Layers(serviceMock.Object, eventMock.Object);
      Assert.Empty(layers);

      layers.Add(new Entity(eventMock.Object));
      Assert.Single(layers);
      Assert.NotNull(layers[string.Empty]);
      Assert.Single(layers[string.Empty]!);
    }

    [Fact]
    public void AddLayer()
    {
      var layer = "Unit Layer";
      var serviceMock = new Mock<IServiceProvider>();
      var eventMock = new Mock<IEventQueue>();

      serviceMock.Setup(x => x.GetService(typeof(IServiceProvider)))
        .Returns(serviceMock.Object);

      var layers = new Layers(serviceMock.Object, eventMock.Object);
      Assert.Empty(layers);

      layers.Add(layer);
      Assert.Single(layers);
      Assert.NotNull(layers[layer]);
      Assert.Empty(layers[layer]!);
    }

    [Fact]
    public void RemoveLayer()
    {
      var serviceMock = new Mock<IServiceProvider>();
      var eventMock = new Mock<IEventQueue>();

      serviceMock.Setup(x => x.GetService(typeof(IServiceProvider)))
        .Returns(serviceMock.Object);

      var layers = new Layers(serviceMock.Object, eventMock.Object);
      var entity = new Entity(eventMock.Object);
      Assert.Empty(layers);

      layers.Add(entity);
      layers.Remove(entity);
      Assert.True(layers.Contains(string.Empty));
      Assert.Empty(layers[string.Empty]!);
    }

    [Fact]
    public void LayerChangesRaiseEventsRightAway()
    {
      var serviceMock = new Mock<IServiceProvider>();
      var eventMock = new Mock<IEventQueue>();
      eventMock.Setup(x => x.HasListeners<LayerChangeEvent>()).Returns(true);
      serviceMock.Setup(x => x.GetService(typeof(IServiceProvider))).Returns(serviceMock.Object);

      var layers = new Layers(serviceMock.Object, eventMock.Object);
      var entity = new Entity(new Mock<IEventQueue>().Object);

      layers.Add(entity, "One");
      eventMock.Verify(x => x.DispatchEventNow(It.Is<LayerChangeEvent>(e => e.Previous == null && e.Current == "One"), entity), Times.Once);

      layers.Add(entity, "One"); // Already there, nothing changes
      layers.Add(entity, "Two");
      eventMock.Verify(x => x.DispatchEventNow(It.Is<LayerChangeEvent>(e => e.Previous == "One" && e.Current == "Two"), entity), Times.Once);

      layers.Remove(entity);
      eventMock.Verify(x => x.DispatchEventNow(It.Is<LayerChangeEvent>(e => e.Previous == "Two" && e.Current == null), entity), Times.Once);

      layers.Add(entity, "Three");
      layers.Clear();
      eventMock.Verify(x => x.DispatchEventNow(It.Is<LayerChangeEvent>(e => e.Previous == "Three" && e.Current == null), entity), Times.Once);
      eventMock.Verify(x => x.DispatchEventNow(It.IsAny<LayerChangeEvent>(), It.IsAny<object?>()), Times.Exactly(5));
    }
  }
}
