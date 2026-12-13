using BlueJay.UI.Component.Reactivity;

namespace BlueJay.UI.Component.Test.Components
{
  /// <summary>
  /// Component with a reactive collection to loop over
  /// </summary>
  public class CollectionComponent : UIComponent
  {
    /// <summary>
    /// The items the loop shows
    /// </summary>
    public readonly ReactiveCollection<int> Items;

    /// <summary>
    /// Constructor to build out the component
    /// </summary>
    public CollectionComponent()
    {
      Items = new ReactiveCollection<int>(1, 2, 3);
    }
  }
}
