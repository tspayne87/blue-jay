using BlueJay.Common.Addons;
using BlueJay.Common.Systems;
using BlueJay.Component.System.Interfaces;
using BlueJay.Core;
using BlueJay.Core.Container;
using BlueJay.Core.Containers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Moq;

namespace BlueJay.Common.Test
{
  public class RenderingSystemTests : SystemTestBase
  {
    private readonly Mock<ISpriteBatchContainer> _batch = new Mock<ISpriteBatchContainer>();
    private readonly ITexture2DContainer _texture;

    public RenderingSystemTests()
    {
      var texture = new Mock<ITexture2DContainer>();
      texture.Setup(x => x.Width).Returns(64);
      texture.Setup(x => x.Height).Returns(32);
      _texture = texture.Object;
    }

    private RenderingSystem Create(Camera? camera = null)
      => new RenderingSystem(_batch.Object, Provider.GetRequiredService<IQuery<PositionAddon, TextureAddon>>(), camera);

    [Fact]
    public void SizeAndEffectsAreUsedWhenDrawing()
    {
      AddEntity(e => e.Add(new PositionAddon(new Vector2(5, 6))), e => e.Add(new TextureAddon(_texture)),
        e => e.Add(new SizeAddon(10, 20)), e => e.Add(new SpriteEffectsAddon(SpriteEffects.FlipHorizontally)));

      Create().OnDraw();

      _batch.Verify(x => x.Draw(_texture, new Rectangle(5, 6, 10, 20), null, Color.White, 0f, Vector2.Zero, SpriteEffects.FlipHorizontally, 0f), Times.Once());
    }

    [Fact]
    public void WithoutASizeTheTextureIsDrawnAtItsOwnSize()
    {
      AddEntity(e => e.Add(new PositionAddon(new Vector2(5, 6))), e => e.Add(new TextureAddon(_texture)), e => e.Add(new ColorAddon(Color.Red)));

      Create().OnDraw();

      _batch.Verify(x => x.Draw(_texture, new Vector2(5, 6), null, Color.Red, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f), Times.Once());
    }

    [Fact]
    public void SpriteSheetFramesUseSizeAndEffects()
    {
      AddEntity(e => e.Add(new PositionAddon(new Vector2(1, 2))), e => e.Add(new TextureAddon(_texture)),
        e => e.Add(new SpriteSheetAddon(2)), e => e.Add(new FrameAddon(1, 100)), e => e.Add(new SizeAddon(8, 8)),
        e => e.Add(new SpriteEffectsAddon(SpriteEffects.FlipVertically)));

      Create().OnDraw();

      _batch.Verify(x => x.DrawFrame(_texture, new Rectangle(1, 2, 8, 8), 1, 2, It.IsAny<int>(), Color.White, 0f, null, SpriteEffects.FlipVertically, 0f), Times.Once());
    }

    [Fact]
    public void TheCameraTransformIsApplied()
    {
      var camera = new Camera { Position = new Vector2(10, 0) };

      Create(camera).OnDraw();

      _batch.Verify(x => x.Begin(It.IsAny<SpriteSortMode>(), null, null, null, null, null, camera.GetTransformMatrix), Times.Once());
    }

    [Fact]
    public void LayersDrawnSeparatelyAreSkipped()
    {
      var entities = Provider.GetRequiredService<IEntityCollection>();
      var game = entities.Add(entities.Create(), "Game");
      game.Add(new PositionAddon(new Vector2(1, 1)));
      game.Add(new TextureAddon(_texture));
      var ui = entities.Add(entities.Create(), "UI");
      ui.Add(new PositionAddon(new Vector2(2, 2)));
      ui.Add(new TextureAddon(_texture));

      var layers = new[] { new SeparatelyDrawnLayer("UI"), new SeparatelyDrawnLayer("UI") };
      new RenderingSystem(_batch.Object, Provider.GetRequiredService<IQuery<PositionAddon, TextureAddon>>(), separatelyDrawn: layers).OnDraw();

      _batch.Verify(x => x.Draw(_texture, new Vector2(1, 1), null, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f), Times.Once());
      _batch.Verify(x => x.Draw(_texture, new Vector2(2, 2), null, It.IsAny<Color>(), It.IsAny<float>(), It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<SpriteEffects>(), It.IsAny<float>()), Times.Never());
    }

    [Fact]
    public void SystemsWithOptionalDependenciesAreCreatedWithoutThem()
    {
      // AddSystem creates systems this way, nothing registers a camera or a game here
      var rendering = ActivatorUtilities.CreateInstance<RenderingSystem>(Provider, _batch.Object);
      var mouse = ActivatorUtilities.CreateInstance<MouseSystem>(Provider);
      Assert.NotNull(rendering);
      Assert.NotNull(mouse);
    }
  }
}
