namespace BlueJay.LDtk.Fields;

/// <summary>
/// A field that has no value set in LDtk
/// </summary>
public class NullField : Field
{
  /// <summary>
  /// The LDtk type of the field, such as <c>Int</c> or <c>Array&lt;String&gt;</c>
  /// </summary>
  public string Type { get; }

  /// <summary>
  /// Constructor to build out a field without a value
  /// </summary>
  /// <param name="identifier">The identifier of the field</param>
  /// <param name="type">The LDtk type of the field</param>
  public NullField(string identifier, string type)
    : base(identifier)
  {
    Type = type ?? string.Empty;
  }
}
