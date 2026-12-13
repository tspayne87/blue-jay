using BlueJay.UI.Component.Attributes;

namespace BlueJay.UI.Component.Test.Components
{
  /// <summary>
  /// The same child component written out many times, the way a menu repeats its buttons
  /// </summary>
  [View(@"<Container>
  <ChildComponent /><ChildComponent /><ChildComponent /><ChildComponent /><ChildComponent />
  <ChildComponent /><ChildComponent /><ChildComponent /><ChildComponent /><ChildComponent />
  <ChildComponent /><ChildComponent /><ChildComponent /><ChildComponent /><ChildComponent />
  <ChildComponent /><ChildComponent /><ChildComponent /><ChildComponent /><ChildComponent />
</Container>")]
  [Component(typeof(ChildComponent))]
  public class ManyChildrenComponent : UIComponent
  {
  }
}
