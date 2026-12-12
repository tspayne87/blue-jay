using BlueJay.Component.System.Interfaces;
using BlueJay.UI.Layout;

namespace BlueJay.UI.Systems
{
  /// <summary>
  /// Runs the UI layout at most once per frame, when it was requested or elements were added, removed, shown or hidden
  /// </summary>
  internal class UILayoutSystem : IUpdateSystem
  {
    /// <summary>
    /// The layout service of this scope
    /// </summary>
    private readonly UILayoutService _layout;

    /// <summary>
    /// Constructor to build out the layout system
    /// </summary>
    /// <param name="layout">The layout service of this scope</param>
    public UILayoutSystem(UILayoutService layout)
    {
      _layout = layout;
    }

    /// <inheritdoc />
    public void OnUpdate()
    {
      _layout.Update();
    }
  }
}
