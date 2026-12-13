namespace BlueJay.Common.Systems
{
  /// <summary>
  /// Names a layer that has a draw system of its own, so <see cref="RenderingSystem"/> leaves its entities alone instead of
  /// drawing their textures a second time. Register one as a singleton per layer, the UI registers its layer this way
  /// </summary>
  public sealed class SeparatelyDrawnLayer
  {
    /// <summary>
    /// The name of the layer
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Constructor to name the layer
    /// </summary>
    /// <param name="name">The name of the layer</param>
    public SeparatelyDrawnLayer(string name)
    {
      Name = name;
    }
  }
}
