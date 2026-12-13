using BlueJay.Common.Events.Mouse;
using BlueJay.Events;
using BlueJay.UI.Events.EventListeners;
using BlueJay.UI.Factories;
using BlueJay.UI.Layout;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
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
      BuildPanels();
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

    [Fact]
    public void ALongListLaysOutInLinearTime()
    {
      // One parent with many children used to cost the square of the child count: each child walked every earlier sibling
      var root = Provider.AddContainer(new Style() { Height = 6000, GridColumns = 2, ColumnGap = new Point(2, 2) });
      for (var i = 0; i < 2000; ++i)
        Provider.AddContainer(new Style() { Height = i % 100 == 0 ? null : 5, HeightTemplate = i % 100 == 0 ? HeightTemplate.Stretch : null }, parent: root);
      Layout();

      var layout = Provider.GetRequiredService<UILayoutService>();

      const int runs = 20;
      var watch = Stopwatch.StartNew();
      for (var i = 0; i < runs; ++i)
      {
        layout.RequestLayout();
        layout.Update();
      }
      watch.Stop();

      var average = watch.Elapsed.TotalMilliseconds / runs;
      _output.WriteLine($"2000 children of one parent, {average:0.000} ms per full layout");
      Assert.True(average < 8, $"A full layout of a 2000 item list took {average:0.000} ms");
    }

    [Fact]
    public void AMouseMoveCostsTheTreeDepthNotTheElementCount()
    {
      Provider.AddEventListener<UIMouseMoveEventListener, MouseMoveEvent>();
      BuildPanels();
      Layout();

      // Alternate between two cells of the first panel, so every move leaves one cell and enters another
      const int moves = 2000;
      var watch = Stopwatch.StartNew();
      for (var i = 0; i < moves; ++i)
        Events.DispatchEventNow(new MouseMoveEvent() { Position = new Point(i % 2 == 0 ? 6 : 30, 8) });
      watch.Stop();

      var average = watch.Elapsed.TotalMilliseconds * 1000 / moves;
      _output.WriteLine($"{average:0.0} microseconds per mouse move over about 900 elements");
      Assert.True(average < 200, $"A mouse move took {average:0.0} microseconds");
    }

    [Fact]
    public void AnUnchangedUICostsNothingEachFrame()
    {
      BuildPanels();
      Layout();

      var layout = Provider.GetRequiredService<UILayoutService>();
      const int frames = 10000;
      var watch = Stopwatch.StartNew();
      for (var i = 0; i < frames; ++i)
        layout.Update();
      watch.Stop();

      var average = watch.Elapsed.TotalMilliseconds * 1000 / frames;
      _output.WriteLine($"{average:0.000} microseconds per frame with nothing to lay out, about 900 elements");
      Assert.True(average < 5, $"An unchanged frame took {average:0.000} microseconds");
    }

    [Fact]
    public void MemoryAllocatedByAFullLayout()
    {
      BuildPanels();
      Layout();

      var layout = Provider.GetRequiredService<UILayoutService>();
      layout.RequestLayout();
      layout.Update();

      // The layout nodes are pooled, so a layout of an unchanged UI should make almost no garbage. It used to be
      // about 243 KB for these 902 elements, one node and one child list per element
      const int runs = 20;
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var i = 0; i < runs; ++i)
      {
        layout.RequestLayout();
        layout.Update();
      }
      var bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / runs;
      _output.WriteLine($"{layout.DrawOrder.Count} elements, {bytes / 1024.0:0.0} KB allocated per full layout");
      Assert.True(bytes < 8 * 1024, $"A full layout of {layout.DrawOrder.Count} elements allocated {bytes / 1024.0:0.0} KB");
    }

    [Fact]
    public void AChangeInASmallTreeDoesNotLayOutTheBigOnes()
    {
      // The two big panels stand for a menu, the small tree for a HUD whose score text changes every frame
      BuildPanels();
      var hud = Provider.AddContainer(new Style() { TextureFont = "Default", Width = 60 });
      var score = Provider.AddText("Score 0", parent: hud);
      Layout();

      var layout = Provider.GetRequiredService<UILayoutService>();
      const int runs = 50;

      var watch = Stopwatch.StartNew();
      for (var i = 0; i < runs; ++i)
      {
        layout.RequestLayout();
        layout.Update();
      }
      var full = watch.Elapsed.TotalMilliseconds / runs;

      watch.Restart();
      for (var i = 0; i < runs; ++i)
      {
        var ta = score.GetAddon<BlueJay.UI.Addons.TextAddon>();
        ta.Text = $"Score {i}";
        score.Update(ta);
        layout.RequestLayout(score);
        layout.Update();
      }
      var partial = watch.Elapsed.TotalMilliseconds / runs;

      _output.WriteLine($"{layout.DrawOrder.Count} elements in 3 trees: full layout {full:0.000} ms, layout of the 2 element tree {partial:0.000} ms");
      Assert.True(partial < full / 2, $"Laying out the small tree took {partial:0.000} ms, a full layout {full:0.000} ms");
    }

    [Fact]
    public void ALayoutDoesNotKeepRemovedElementsAlive()
    {
      // The pooled layout nodes must let go of their elements, or a removed element would live until the pool reused its node
      var removed = AddAndRemovePanel();
      Layout();

      GC.Collect();
      GC.WaitForPendingFinalizers();
      GC.Collect();
      Assert.False(removed.IsAlive);
    }

    /// <summary>
    /// Lays out a small panel, then removes it, in its own method so no local keeps the panel alive
    /// </summary>
    /// <returns>Will return a weak reference to the removed panel</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private WeakReference AddAndRemovePanel()
    {
      var root = Provider.AddContainer(new Style() { TextureFont = "Default" });
      Provider.AddText("Gone soon", parent: root);
      Layout();

      Provider.RemoveUIEntity(root);
      return new WeakReference(root);
    }

    [Fact]
    public void TheUIHoldsNoTexturesOfItsOwn()
    {
      // Text and nine patches are drawn straight from their font and patch texture, so laying out at screen size makes
      // no texture for any element. Only images and sprites hold one, and those come from the content
      BuildPanels();
      Layout();
      foreach (var cell in Provider.GetRequiredService<UILayoutService>().DrawOrder.Where(x => !x.Contains<BlueJay.UI.Addons.TextAddon>()).Take(50).ToList())
      {
        var sa = cell.GetAddon<BlueJay.UI.Addons.StyleAddon>();
        sa.Style.NinePatch = NinePatch();
        cell.Update(sa);
      }
      Layout(1280, 720);

      var layout = Provider.GetRequiredService<UILayoutService>();
      var textures = layout.DrawOrder.Count(x => x.TryGetAddon<BlueJay.Common.Addons.TextureAddon>(out var ta) && ta.Texture != null);
      _output.WriteLine($"{layout.DrawOrder.Count} elements at 1280x720, 50 of them with a nine patch: {textures} textures held by elements");
      Assert.Equal(0, textures);
    }

    /// <summary>
    /// A 27 x 27 nine patch with a mock texture
    /// </summary>
    private static BlueJay.Core.NinePatch NinePatch()
    {
      var texture = new global::Moq.Mock<BlueJay.Core.Container.ITexture2DContainer>();
      texture.Setup(x => x.Width).Returns(27);
      texture.Setup(x => x.Height).Returns(27);
      return new BlueJay.Core.NinePatch(texture.Object);
    }

    [Fact]
    public void AHoverThatOnlyChangesColorSkipsTheLayout()
    {
      Provider.AddEventListener<UIMouseMoveEventListener, MouseMoveEvent>();
      BuildPanels(new ChildStyle() { TextColor = Color.Red, BackgroundColor = Color.Gray });
      Layout();

      // Every move leaves one cell and enters another, both have a hover style that only changes colors
      var layout = Provider.GetRequiredService<UILayoutService>();
      const int moves = 2000;
      var requested = 0;
      var watch = Stopwatch.StartNew();
      for (var i = 0; i < moves; ++i)
      {
        Events.DispatchEventNow(new MouseMoveEvent() { Position = new Point(i % 2 == 0 ? 6 : 30, 8) });
        if (layout.IsLayoutRequested) requested++;
        layout.Update();
      }
      watch.Stop();

      var average = watch.Elapsed.TotalMilliseconds * 1000 / moves;
      _output.WriteLine($"{average:0.0} microseconds per mouse move and frame with color only hover styles, {requested} of {moves} moves asked for a layout");
      Assert.Equal(0, requested);
    }

    /// <summary>
    /// Two panels of 50 rows of a 4 column grid, each cell a container holding text: about 900 elements in all
    /// </summary>
    /// <param name="cellHover">The hover style of each cell, if any</param>
    private void BuildPanels(ChildStyle? cellHover = null)
    {
      // 50 rows of a 4 column grid, each cell a container holding text: 1 + 50 + 50 * 4 * 2 = 451 containers and texts,
      // plus a second panel the same size, about 900 elements in all
      for (var panel = 0; panel < 2; ++panel)
      {
        var root = Provider.AddContainer(new Style() { TextureFont = "Default", Padding = new Padding(4) });
        for (var row = 0; row < 50; ++row)
        {
          var line = Provider.AddContainer(new Style() { GridColumns = 4, ColumnGap = new Point(2, 2) }, parent: root);
          for (var col = 0; col < 4; ++col)
          {
            var cell = Provider.AddContainer(new Style() { Padding = new Padding(2) }, cellHover == null ? null : CopyHover(cellHover), parent: line);
            Provider.AddText($"Item {row}-{col}", parent: cell);
          }
        }
      }
    }

    /// <summary>
    /// Every cell needs its own hover style, since the style is chained to the cell's base style
    /// </summary>
    private static ChildStyle CopyHover(ChildStyle hover)
    {
      var copy = new ChildStyle();
      copy.Merge(hover);
      return copy;
    }
  }
}
