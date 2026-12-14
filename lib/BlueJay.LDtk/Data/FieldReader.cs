using System.Text.Json;
using BlueJay.Core;
using BlueJay.LDtk.Fields;
using Microsoft.Xna.Framework;

namespace BlueJay.LDtk.Data;

/// <summary>
/// Turns the custom field values of an LDtk entity into typed fields. Values are read from JSON, since LDtk saves them
/// as whatever the field's type is
/// </summary>
internal static class FieldReader
{
  /// <summary>
  /// Reads a field
  /// </summary>
  /// <param name="project">The project the field belongs to, for tilesets, enums and entity references</param>
  /// <param name="field">The field as read from the file</param>
  /// <returns>Will return the typed field, a <see cref="NullField"/> when it has no value</returns>
  public static Field Read(LDtkProject project, FieldInstance field)
  {
    var value = AsJson(field.Value);
    var type = field.Type ?? string.Empty;

    // Arrays are saved as Array<Type>, each item read as its own field with the array's identifier
    if (type.StartsWith("Array<", StringComparison.Ordinal) && type.EndsWith('>'))
    {
      if (value.ValueKind != JsonValueKind.Array)
        return new NullField(field.Identifier, type);

      var itemType = type.Substring(6, type.Length - 7);
      var items = new List<Field>();
      foreach (var item in value.EnumerateArray())
        items.Add(ReadValue(project, field.Identifier, itemType, item));
      return new ArrayField(field.Identifier, itemType, items);
    }
    return ReadValue(project, field.Identifier, type, value);
  }

  /// <summary>
  /// Reads one value of a field
  /// </summary>
  /// <param name="project">The project the field belongs to</param>
  /// <param name="identifier">The identifier of the field</param>
  /// <param name="type">The LDtk type of the value, such as <c>Int</c> or <c>LocalEnum.Doors</c></param>
  /// <param name="value">The value</param>
  /// <returns>Will return the typed field</returns>
  private static Field ReadValue(LDtkProject project, string identifier, string type, JsonElement value)
  {
    if (value.ValueKind == JsonValueKind.Null || value.ValueKind == JsonValueKind.Undefined)
      return new NullField(identifier, type);

    var dot = type.IndexOf('.');
    switch (dot < 0 ? type : type.Substring(0, dot))
    {
      case "Int":
      case "Integer":
        return new IntegerField(identifier, value.GetInt32());
      case "Float":
        return new FloatField(identifier, value.GetSingle());
      case "Bool":
      case "Boolean":
        return new BooleanField(identifier, value.GetBoolean());
      case "String":
        return new StringField(identifier, value.GetString()!);
      case "Multilines":
        return new MultilinesField(identifier, value.GetString()!.Split('\n'));
      case "Color":
        return new ColorField(identifier, value.GetString()!.FromRGBAHex());
      case "FilePath":
        return new FilePathField(identifier, value.GetString()!);
      case "LocalEnum":
      case "ExternEnum":
        return ReadEnum(project, identifier, type.Substring(dot + 1), value.GetString()!);
      case "Tile":
        return ReadTile(project, identifier, Deserialize<TilesetRectangle>(value));
      case "EntityRef":
        return ReadEntityRef(project, identifier, Deserialize<ReferenceToAnEntityInstance>(value));
      case "Point":
        var point = Deserialize<GridPoint>(value);
        return new PointField(identifier, new Point((int)point.Cx, (int)point.Cy));
    }
    throw new NotSupportedException($"Field type '{type}' is not supported.");
  }

  /// <summary>
  /// Reads an enum value, with the tile LDtk shows for it when it has one
  /// </summary>
  private static EnumField ReadEnum(LDtkProject project, string identifier, string enumName, string value)
  {
    var definition = project.GetEnum(enumName);
    var enumValue = definition.Values.FirstOrDefault(x => x.Id == value)
      ?? throw new InvalidOperationException($"Enum value '{value}' not found in enum '{enumName}'.");

    if (enumValue.TileRect == null)
      return new EnumField(identifier, value, enumType: enumName);

    var rect = enumValue.TileRect;
    var texture = project.LoadTileset(project.GetTileset(rect.TilesetUid));
    return new EnumField(identifier, value, texture, new Rectangle((int)rect.X, (int)rect.Y, (int)rect.W, (int)rect.H), enumName);
  }

  /// <summary>
  /// Reads a tile: its tileset's texture and where the tile is in it
  /// </summary>
  private static TileField ReadTile(LDtkProject project, string identifier, TilesetRectangle rect)
  {
    var texture = project.LoadTileset(project.GetTileset(rect.TilesetUid));
    return new TileField(identifier, texture, new Rectangle((int)rect.X, (int)rect.Y, (int)rect.W, (int)rect.H));
  }

  /// <summary>
  /// Reads a reference to another entity. The entity, its layer, level and world are null when it is not in the project
  /// (for example in a level saved in its own file)
  /// </summary>
  private static EntityRefField ReadEntityRef(LDtkProject project, string identifier, ReferenceToAnEntityInstance reference)
  {
    var entity = project.FindEntity(reference.EntityIid);
    return new EntityRefField(identifier, entity?.Layer.Level.World, entity?.Layer.Level, entity?.Layer, entity);
  }

  /// <summary>
  /// Reads a JSON object value as one of the LDtk types
  /// </summary>
  private static T Deserialize<T>(JsonElement value)
    => value.Deserialize<T>(Converter.Settings) ?? throw new InvalidOperationException($"Could not read a {typeof(T).Name} field value.");

  /// <summary>
  /// The value as JSON. It already is when the project was read from JSON; values set in code are turned into JSON
  /// </summary>
  private static JsonElement AsJson(object? value)
    => value switch
    {
      JsonElement element => element,
      null => default,
      _ => JsonSerializer.SerializeToElement(value, value.GetType(), Converter.Settings),
    };
}
