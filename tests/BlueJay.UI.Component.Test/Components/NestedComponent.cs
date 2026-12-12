using BlueJay.UI.Component.Reactivity;

namespace BlueJay.UI.Component.Test.Components
{
  /// <summary>
  /// Component with two reactive values, used to nest an if or a for inside another one
  /// </summary>
  public class NestedComponent : UIComponent
  {
    /// <summary>
    /// The number of items the outer loop shows
    /// </summary>
    public readonly ReactiveProperty<int> Count;

    /// <summary>
    /// The value the inner if and for watch
    /// </summary>
    public readonly ReactiveProperty<int> Show;

    /// <summary>
    /// Constructor to build out the component
    /// </summary>
    public NestedComponent()
    {
      Count = new ReactiveProperty<int>(0);
      Show = new ReactiveProperty<int>(0);
    }
  }
}
