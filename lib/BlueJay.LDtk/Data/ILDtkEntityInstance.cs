using BlueJay.LDtk.Fields;

namespace BlueJay.LDtk.Data;

/// <summary>
/// An entity placed in an LDtk level
/// </summary>
public interface ILDtkEntityInstance
{
  /// <summary>
  /// The identifier of the entity's definition
  /// </summary>
  string Identifier { get; }

  /// <summary>
  /// The unique instance id of the entity
  /// </summary>
  string Iid { get; }

  /// <summary>
  /// The custom fields of the entity, in the order of its definition. A field without a value is a <see cref="NullField"/>
  /// </summary>
  IEnumerable<Field> Fields { get; }
}
