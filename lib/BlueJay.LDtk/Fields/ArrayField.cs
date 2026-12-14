namespace BlueJay.LDtk.Fields;

/// <summary>
/// A field holding a list of values. Each item is a field of its own with the array's identifier, items without a value
/// are a <see cref="NullField"/>
/// </summary>
public class ArrayField : Field
{
  /// <summary>
  /// The LDtk type of the items, such as <c>Int</c> or <c>LocalEnum.Doors</c>
  /// </summary>
  public string ItemType { get; }

  /// <summary>
  /// The items
  /// </summary>
  public IReadOnlyList<Field> Items { get; }

  /// <summary>
  /// Constructor to build out an array field
  /// </summary>
  /// <param name="identifier">The identifier of the field</param>
  /// <param name="itemType">The LDtk type of the items</param>
  /// <param name="items">The items</param>
  public ArrayField(string identifier, string itemType, IReadOnlyList<Field> items)
    : base(identifier)
  {
    ItemType = itemType ?? string.Empty;
    Items = items ?? throw new ArgumentNullException(nameof(items));
  }
}
