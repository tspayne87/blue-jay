using BlueJay.LDtk.Fields;
using Microsoft.Xna.Framework;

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
  /// The top left corner of the entity in its level, in pixels. LDtk saves the position of the entity's pivot, this is
  /// moved back by the pivot so it can be drawn from directly
  /// </summary>
  Point Position { get; }

  /// <summary>
  /// The width and height of the entity, in pixels
  /// </summary>
  Point Size { get; }

  /// <summary>
  /// The tile LDtk shows for the entity in the editor (its definition's tile, or the one from its tile field), null when
  /// it is shown as a shape. It is stretched to the entity's size here; the definition's tile render mode is not applied
  /// </summary>
  LDtkTile? Tile { get; }

  /// <summary>
  /// The custom fields of the entity, in the order of its definition. A field without a value is a <see cref="NullField"/>
  /// </summary>
  IEnumerable<Field> Fields { get; }
}
