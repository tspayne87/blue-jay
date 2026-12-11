namespace BlueJay.UI.Test
{
  /// <summary>
  /// Tests for the shared word wrapping, every character is measured as 8 pixels wide
  /// </summary>
  public class TextWrapperTests
  {
    private static string Wrap(string text, int width) => TextWrapper.Wrap(text, width, x => x.Length * 8);

    [Theory]
    [InlineData("aaaa bbbb", 100, "aaaa bbbb")]
    [InlineData("aaaa bbbb", 40, "aaaa\nbbbb")]
    [InlineData("aaaa   bbbb", 40, "aaaa\nbbbb")]
    [InlineData("a\n\nb", 100, "a\n\nb")]
    [InlineData("a\r\nb", 100, "a\nb")]
    [InlineData("abcdefghij", 32, "abcd\nefgh\nij")]
    [InlineData("ab cdefghij", 32, "ab\ncdef\nghij")]
    [InlineData("ab ", 100, "ab ")]
    [InlineData("  ab", 100, "  ab")]
    [InlineData("", 100, "")]
    [InlineData("aaaa bbbb", 0, "aaaa bbbb")]
    public void Wraps(string text, int width, string expected)
    {
      Assert.Equal(expected, Wrap(text, width));
    }
  }
}
