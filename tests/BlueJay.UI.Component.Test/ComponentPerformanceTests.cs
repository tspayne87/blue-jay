using BlueJay.Moq;
using System;
using System.Linq;
using BlueJay.UI.Component.Test.Components;
using System.Diagnostics;
using Xunit.Abstractions;

namespace BlueJay.UI.Component.Test
{
  /// <summary>
  /// Keeps an eye on how long building component trees takes and how much memory it uses
  /// </summary>
  public class ComponentPerformanceTests : ComponentTest
  {
    private readonly ITestOutputHelper _output;

    public ComponentPerformanceTests(ITestOutputHelper output)
    {
      _output = output;
    }

    [Fact]
    public void ARepeatedComponentIsCheapToBuild()
    {
      // Warm up, so the first parse of the grammar and JIT are not counted
      _game.Provider.ParseJayTML("<ManyChildrenComponent />", typeof(PerformanceHostComponent))!.GenerateUI();

      const int runs = 20;
      var bytes = GC.GetAllocatedBytesForCurrentThread();
      var watch = Stopwatch.StartNew();
      for (var i = 0; i < runs; ++i)
        _game.Provider.ParseJayTML("<ManyChildrenComponent />", typeof(PerformanceHostComponent))!.GenerateUI();
      watch.Stop();
      bytes = (GC.GetAllocatedBytesForCurrentThread() - bytes) / runs;

      var average = watch.Elapsed.TotalMilliseconds / runs;
      _output.WriteLine($"A component holding 20 child components: {average:0.000} ms and {bytes / 1024.0:0.0} KB per build");
      Assert.True(average < 50, $"Building took {average:0.000} ms");
    }

    [Fact]
    public void AListOf200RowsIsCheapToBuild()
    {
      _game.Provider.ParseJayTML("<ListComponent />", typeof(PerformanceHostComponent))!.GenerateUI();

      const int runs = 5;
      var bytes = GC.GetAllocatedBytesForCurrentThread();
      var watch = Stopwatch.StartNew();
      for (var i = 0; i < runs; ++i)
      {
        var node = _game.Provider.ParseJayTML("<ListComponent />", typeof(PerformanceHostComponent))!;
        node.GenerateUI();
        var list = (ListComponent)node.RootComponent!.Children[0];
        list.Items.Value = Enumerable.Range(0, 200).ToList();
      }
      watch.Stop();
      bytes = (GC.GetAllocatedBytesForCurrentThread() - bytes) / runs;

      var average = watch.Elapsed.TotalMilliseconds / runs;
      _output.WriteLine($"A list of 200 rows: {average:0.000} ms and {bytes / 1024.0:0.0} KB per build");
      Assert.True(average < 500, $"Building took {average:0.000} ms");
    }

    [Fact]
    public void AddingARowToALongListIsCheap()
    {
      var node = _game.Provider.ParseJayTML("<ListComponent />", typeof(PerformanceHostComponent))!;
      node.GenerateUI();
      var list = (ListComponent)node.RootComponent!.Children[0];
      list.Items.Value = Enumerable.Range(0, 200).ToList();

      const int runs = 20;
      var bytes = GC.GetAllocatedBytesForCurrentThread();
      var watch = Stopwatch.StartNew();
      for (var i = 0; i < runs; ++i)
        list.Items.Add(200 + i);
      watch.Stop();
      bytes = (GC.GetAllocatedBytesForCurrentThread() - bytes) / runs;

      var average = watch.Elapsed.TotalMilliseconds / runs;
      _output.WriteLine($"Adding a row to a list of 200: {average:0.000} ms and {bytes / 1024.0:0.0} KB per add");
      Assert.Equal(220, _game.Provider.GetUIDebugStructureString().Split('\n').Count(x => x.Contains("Text: Row")));
    }
  }
}
