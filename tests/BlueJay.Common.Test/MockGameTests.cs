namespace BlueJay.Common.Test
{
  public class MockGameTests : SystemTestBase
  {
    [Fact]
    public void TextureFontsCanBeAddedAndMeasured()
    {
      var font = Game.AddTextureFont("default", letterWidth: 8, letterHeight: 10);

      Assert.Same(font, Game.Fonts.TextureFonts["default"]);
      Assert.Equal(new Microsoft.Xna.Framework.Vector2(24, 10), font.MeasureString("abc"));
    }
  }
}
