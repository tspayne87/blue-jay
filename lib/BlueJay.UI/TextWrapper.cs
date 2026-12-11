using System.Text;

namespace BlueJay.UI
{
  /// <summary>
  /// Word wrapping shared by every font type the UI supports
  /// </summary>
  public static class TextWrapper
  {
    /// <summary>
    /// Wraps the text so every line fits in the width
    /// </summary>
    /// <remarks>
    /// Explicit new lines are kept. Words wrap at whitespace, and a word wider than the width is split between characters.
    /// Whitespace inside a line is kept as it is, trailing whitespace is dropped from lines that wrapped, and the last line
    /// of each paragraph keeps its trailing whitespace so callers can measure a caret placed after it.
    /// </remarks>
    /// <param name="text">The text to wrap</param>
    /// <param name="width">The width every line has to fit in, a width of zero or less returns the text as is</param>
    /// <param name="measureWidth">Measures the width of a string</param>
    /// <returns>Will return the wrapped text with lines separated by '\n'</returns>
    public static string Wrap(string text, int width, Func<string, float> measureWidth)
    {
      if (string.IsNullOrEmpty(text) || width <= 0)
        return text;

      var lines = new List<string>();
      foreach (var paragraph in text.Replace("\r\n", "\n").Split('\n'))
        WrapParagraph(paragraph, width, measureWidth, lines);
      return string.Join("\n", lines);
    }

    /// <summary>
    /// Wraps a single paragraph that has no new lines in it
    /// </summary>
    /// <param name="paragraph">The paragraph to wrap</param>
    /// <param name="width">The width every line has to fit in</param>
    /// <param name="measureWidth">Measures the width of a string</param>
    /// <param name="lines">The lines the wrapped paragraph gets added to</param>
    private static void WrapParagraph(string paragraph, int width, Func<string, float> measureWidth, List<string> lines)
    {
      var line = new StringBuilder();
      var index = 0;
      while (index < paragraph.Length)
      {
        // Read the next run of either whitespace or non whitespace characters
        var start = index;
        var isSpace = char.IsWhiteSpace(paragraph[index]);
        while (index < paragraph.Length && char.IsWhiteSpace(paragraph[index]) == isSpace)
          index++;
        var run = paragraph.Substring(start, index - start);

        if (isSpace)
        { // Whitespace never forces a wrap, it is trimmed if the next word wraps
          line.Append(run);
          continue;
        }

        if (measureWidth(line + run) <= width)
        {
          line.Append(run);
          continue;
        }

        // The word does not fit on this line so start a new one, dropping a line that only had whitespace on it
        if (line.ToString().Trim().Length > 0)
          lines.Add(line.ToString().TrimEnd());
        line.Clear();

        if (measureWidth(run) <= width)
        {
          line.Append(run);
          continue;
        }

        // The word is wider than the width on its own so split it between characters
        foreach (var ch in run)
        {
          if (line.Length > 0 && measureWidth(line.ToString() + ch) > width)
          {
            lines.Add(line.ToString());
            line.Clear();
          }
          line.Append(ch);
        }
      }
      lines.Add(line.ToString());
    }
  }
}
