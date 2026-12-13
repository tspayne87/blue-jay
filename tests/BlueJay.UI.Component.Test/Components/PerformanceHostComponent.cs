using BlueJay.UI.Component.Attributes;

namespace BlueJay.UI.Component.Test.Components
{
  /// <summary>
  /// Holds the components the performance tests build, so they go through the same path as components inside a view
  /// </summary>
  [Component(typeof(ManyChildrenComponent), typeof(ListComponent))]
  public class PerformanceHostComponent : UIComponent
  {
  }
}
