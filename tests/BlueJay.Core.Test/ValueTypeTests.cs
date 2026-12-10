using Xunit;

namespace BlueJay.Core.Test
{
  public class ValueTypeTests
  {
    [Fact]
    public void SwappedSizesHashDifferently()
    {
      Assert.NotEqual(new Size(1, 2).GetHashCode(), new Size(2, 1).GetHashCode());
      Assert.Equal(new Size(3, 4).GetHashCode(), new Size(3, 4).GetHashCode());
    }

    [Fact]
    public void DefaultRectangleSideIsNone()
    {
      Assert.Equal(RectangleSide.None, default(RectangleSide));
    }
  }
}
