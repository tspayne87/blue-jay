using BlueJay.UI.Factories;
using BlueJay.UI.Layout;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using Xunit.Abstractions;

namespace BlueJay.UI.Test
{
  /// <summary>
  /// Keeps an eye on how long a full layout takes, the layout service lays out every tree on each request
  /// </summary>
  public class LayoutPerformanceTests : UITestBase
  {
    private readonly ITestOutputHelper _output;

    public LayoutPerformanceTests(ITestOutputHelper output)
    {
      _output = output;
    }

    [Fact]
    public void AFullLayoutOfAThousandElementsIsCheap()
    {
      // 50 rows of a 4 column grid, each cell a container holding text: 1 + 50 + 50 * 4 * 2 = 451 containers and texts,
      // plus a second panel the same size, about 900 elements in all
      for (var panel = 0; panel < 2; ++panel)
      {
        var root = Provider.AddContainer(new Style() { TextureFont = "Default", Padding = new Padding(4) });
        for (var row = 0; row < 50; ++row)
        {
          var line = Provider.AddContainer(new Style() { GridColumns = 4, ColumnGap = new Microsoft.Xna.Framework.Point(2, 2) }, parent: root);
          for (var col = 0; col < 4; ++col)
          {
            var cell = Provider.AddContainer(new Style() { Padding = new Padding(2) }, parent: line);
            Provider.AddText($"Item {row}-{col}", parent: cell);
          }
        }
      }
      Layout();

      var layout = Provider.GetRequiredService<UILayoutService>();
      var count = layout.DrawOrder.Count;

      const int runs = 50;
      var watch = Stopwatch.StartNew();
      for (var i = 0; i < runs; ++i)
      {
        layout.RequestLayout();
        layout.Update();
      }
      watch.Stop();

      var average = watch.Elapsed.TotalMilliseconds / runs;
      _output.WriteLine($"{count} elements, {average:0.000} ms per full layout");

      // A generous bound so a slow machine does not fail it, a 60 fps frame is 16.7 ms
      Assert.True(average < 8, $"A full layout of {count} elements took {average:0.000} ms");
    }
  }
}
