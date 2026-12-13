using BlueJay.UI.Component.Attributes;
using BlueJay.UI.Component.Reactivity;

namespace BlueJay.UI.Component.Test.Components
{
  /// <summary>
  /// A list of rows, each a styled container with text and a child component, used to time building and changing lists
  /// </summary>
  [View(@"<Container Style=""GridColumns: 1"">
  <Container for=""#item in {{Items}}"" Style=""Padding: 2; TextColor: 217, 87, 99; BackgroundColor::Hover: 20, 20, 20"">Row {{#item}} <ChildComponent /></Container>
</Container>")]
  [Component(typeof(ChildComponent))]
  public class ListComponent : UIComponent
  {
    /// <summary>
    /// The rows to show
    /// </summary>
    public readonly ReactiveCollection<int> Items;

    /// <summary>
    /// Constructor to build out the component
    /// </summary>
    public ListComponent()
    {
      Items = new ReactiveCollection<int>();
    }
  }
}
