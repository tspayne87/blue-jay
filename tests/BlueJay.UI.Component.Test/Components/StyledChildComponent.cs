using BlueJay.UI.Component.Attributes;

namespace BlueJay.UI.Component.Test.Components
{
  /// <summary>
  /// A component whose root has its own style, so styles written where it is used are merged into it
  /// </summary>
  [View("<Container Style=\"Height: 5\">Child</Container>")]
  public class StyledChildComponent : UIComponent
  {
  }
}
