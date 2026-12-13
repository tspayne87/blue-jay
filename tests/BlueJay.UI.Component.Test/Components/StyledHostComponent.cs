using BlueJay.UI.Component.Attributes;

namespace BlueJay.UI.Component.Test.Components
{
  /// <summary>
  /// Uses <see cref="StyledChildComponent"/> twice, with a style on the first use only
  /// </summary>
  [Component(typeof(StyledChildComponent))]
  public class StyledHostComponent : UIComponent
  {
  }
}
