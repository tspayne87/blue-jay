# BlueJay LDtk
This project is meant to integrate with the LDtk editor, the main purpose of this project is to be a mirror to how LDtk creates its elements but make it easier to traverse down the JSON object.  This framework makes it easier to work with the schema instead of having to do lookup constantly to find elements in the schema itself.  It will also fire off various events to trigger when the data points are included into the system.  It will also load internal embedded and not embedded graphics that the ldtk editor uses when building out the structure for the game itself.

## JSON Schema
The LDTK schema comes from the ./ldtk.schema.json file when data needs to be updated.

## Loading a project
- Register the service with `AddBlueJayLDtk()`. It is scoped, so a project is loaded into the event queue of the view that asks for it.
- `ILDtkService.LoadFile(assetName)` loads a project built by `BlueJay.LDtk.Pipeline` and returns its worlds. It queues an `LDtkLoadWorldEvent`, `LDtkLoadLevelEvent`, `LDtkLoadLayerEvent` and `LDtkLoadEntityEvent` for everything in it, layers bottom first so they are created in the order they are drawn.
- A project that does not use multiple worlds keeps its levels on the root. It is given one world, named `World`, holding them.
- The worlds, levels, layers and entities are wrapped once when the project is loaded (`LDtkProject`), with lookups for tilesets, enums and entities by IID. Nothing is looked up from the service provider.
- Paths in the project (tilesets) are relative to the project's asset folder. They become asset names without their extension, with `..` resolved: `../Tiles/dungeon.png` in `Maps/World` is `Tiles/dungeon`.

## Entities
An entity has its definition's `Identifier`, its `Iid`, its `Size` and its `Position`. LDtk saves the position of the entity's pivot; `Position` is moved back by the pivot to the entity's top left corner, so it can be drawn from directly.

## Sample
`LDtkView` in `BlueJay.Shared` loads `SampleMap` through `ILDtkService`. Its listeners turn the queued events into entities drawn by the common `RenderingSystem`: each tile layer is baked with `CreateTexture` onto its own entity layer, and each map entity with a tile field is drawn as that tile, one frame of its tileset. Tilesets the map uses must be in `Content.mgcb`.

## Fields
An entity's `Fields` are read the first time they are asked for. LDtk saves each value as JSON in its own shape, and `FieldReader` turns it into a typed field:
- `Int`, `Float`, `Bool`, `String`, `Color`, `FilePath`, `Point`: the matching field. Multi-line text is a `StringField` with new lines.
- `LocalEnum` and `ExternEnum`: an `EnumField` with the value (`Enum`), the enum's name (`EnumType`) and the tile LDtk shows for it, if any.
- `Tile`: a `TileField` with the tileset's texture and the tile's rectangle.
- `EntityRef`: an `EntityRefField` with the entity, its layer, level and world. They are null when the entity is not in the project.
- `Array<...>`: an `ArrayField` whose items are fields of their own.
- A field without a value is a `NullField` holding its LDtk type.

## Not supported yet
- Levels saved in their own files (`externalRelPath`) load with no layers.
- Layers are only baked into a texture (`CreateTexture`); layer offsets are ignored and there is no system drawing them as entities.
