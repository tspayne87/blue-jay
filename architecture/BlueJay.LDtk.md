# BlueJay LDtk
This project is meant to integrate with the LDtk editor, the main purpose of this project is to be a mirror to how LDtk creates its elements but make it easier to traverse down the JSON object.  This framework makes it easier to work with the schema instead of having to do lookup constantly to find elements in the schema itself.  It will also fire off various events to trigger when the data points are included into the system.  It will also load internal embedded and not embedded graphics that the ldtk editor uses when building out the structure for the game itself.

## JSON Schema
The LDTK schema is in ./ldtk.schema.json. `LDtkObject.cs` is no longer generated from all of it: it is a trimmed, hand-kept model with only what a game reads, under the same class and JSON names. To read something else from the file, add the property (with its `JsonPropertyName`) to the matching class.

## The model
The model keeps what it takes to draw the tiles and what game code uses:
- **Project:** worlds or root levels, the world layout and its grid, if levels are saved in their own files, the version.
- **Definitions:** tilesets (image, sizes, spacing, tags, enum tags and text per tile), enums and external enums (values, colors, icons), layers (type, grid size, tileset, IntGrid values and groups, parallax), entities (size, color, pivot, tags, tile and how it is fitted).
- **Levels:** position, depth, size, background color and image, neighbours, fields, layers. **Layers:** placement, opacity, visibility, tileset, IntGrid values, tiles, entities. **Entities:** position, cell, pivot, size, tags, color, tile, fields.

Left out and skipped while reading: auto-layer rules (the bulk of most files), field definitions, the table of contents, custom commands, editor and export settings, backups, cached tileset pixel data, and LDtk's own tile ids per auto rule. Fewer types means less to compile the first time a project is read: the sample's first read compiles 568 methods instead of about 1,320.

## Loading a project
- Register the service with `AddBlueJayLDtk()`. It is scoped, so a project is loaded into the event queue of the view that asks for it.
- `ILDtkService.LoadFile(assetName)` loads a project built by `BlueJay.LDtk.Pipeline` and returns its worlds. It queues an `LDtkLoadWorldEvent`, `LDtkLoadLevelEvent`, `LDtkLoadLayerEvent` and `LDtkLoadEntityEvent` for everything in it, layers bottom first so they are created in the order they are drawn.
- A project that does not use multiple worlds keeps its levels on the root. It is given one world, named `World`, holding them.
- The worlds, levels, layers and entities are wrapped once when the project is loaded (`LDtkProject`), with lookups for tilesets, enums and entities by IID. Nothing is looked up from the service provider.
- Paths in the project (tilesets) are relative to the project's asset folder. They become asset names without their extension, with `..` resolved: `../Tiles/dungeon.png` in `Maps/World` is `Tiles/dungeon`.

## Game data
- **IntGrid:** `CreateIntGrid()` gives the values row by row with a `[x, y]` indexer (0 outside the grid), `ValueAt(pixel)`, and the layer's value definitions: `GetDefinition(value)` and `Is(x, y, "Wall")` use the names, colors and groups set in LDtk.
- **Levels:** `Fields` and `GetField(name)` for the level's own fields, read like entity fields; `Neighbours` (direction and level id, found with `World.GetLevelByIid`); `Depth`; `World`.
- **Worlds:** `Layout` (Free, GridVania, LinearHorizontal, LinearVertical) and `GetLevelByIid`.
- **Entities:** `Tags` and `HasTag` from the entity's definition, `GridPosition`, `Color` (the color LDtk shows it in), `Layer`, and `GetField(name)`.
- **Tilesets:** a tile or auto layer's `Tileset` gives the tileset's `Tags`, each tile's enum tags (`GetEnumTags`, `HasEnumTag(tileId, "Solid")`) and text (`GetCustomData`), and `GetSourceRectangle(tileId)` with spacing and padding. Tile ids are on `LDtkLayerTile.TileId`.

## Entities
An entity has its definition's `Identifier`, its `Iid`, its `Size` and its `Position`. LDtk saves the position of the entity's pivot; `Position` is moved back by the pivot to the entity's top left corner, so it can be drawn from directly. `Tile` is the tile LDtk shows for the entity in the editor (its definition's tile, or the one from its tile field), null when it is shown as a shape; its tileset is loaded the first time it is asked for.

## Drawing
- **Placement.** A level has its `WorldPosition` and `Size`; a layer has its `Level`, its `Offset` (the layer definition's offset plus its own), `GridSize` and `Size`. Entity positions are relative to their level, so a thing is drawn at the level's world position plus the layer offset plus its own position.
- **Tile layers.** Give an entity a `PositionAddon` (where the world's origin is drawn) and an `LDtkTileLayerAddon` (the layer, its tileset from `LoadTileset()`, and a scale), and register `LDtkRenderingSystem`. It draws the tiles every frame with point sampling, placed by their level and offset, in entity layer order, after the camera if the view has one. Nothing is baked, so there is no texture to keep or rebuild. Register it before the systems that draw on top of the map.
- **Only what is on screen.** `LDtkRenderingSystem` works out the area on screen from `IScreenViewport` and the camera's transform, and each layer draws only the tiles that touch it, so a big map costs about the same per frame as a small one. Without a screen size every tile is drawn. `DrawTiles` takes the same area as an optional `view`, in the space of its `position`.
- **Tiles.** A tile or auto layer reads its tiles once, when the project is loaded, into `Tiles`: small `LDtkLayerTile` structs (position, tileset source, tile id, alpha, flip), about 28 bytes each against about 180 for the file's objects. They are sorted by grid row then column, keeping LDtk's order for tiles in the same cell, which is what lets a layer find the tiles in view by row. `Instance.GridTiles` and `Instance.AutoLayerTiles` are emptied then so the file's tile objects can be freed; read `Tiles` instead.
- **Level backgrounds.** A level has its `BackgroundColor` (the project's default when it sets none, transparent when there is none). An entity with a `PositionAddon` and an `LDtkLevelAddon` has its level's background drawn by `LDtkRenderingSystem` under every tile layer, placed by the level's world position.
- **Visibility and transparency.** Layers hidden in LDtk (`Visible`) are loaded but not drawn by the system. Each tile is drawn with the layer's opacity times its own alpha.
- **Baking.** `CreateTexture` still bakes a layer into a render target the size of the layer. The caller owns it and should dispose it; its contents can be lost if the graphics device is reset. `DrawTiles` draws a layer into a sprite batch the caller has begun.

## Sample
`LDtkView` in `BlueJay.Shared` loads `SampleMap` through `ILDtkService`. Its listeners turn the queued events into entities: each level gets an `LDtkLevelAddon` for its background, each tile layer an `LDtkTileLayerAddon` on its own entity layer, and each map entity that LDtk shows as a tile is drawn by the common `RenderingSystem` as its `Tile`, one frame of its tileset. The pipeline builds the tilesets the map uses, so `Content.mgcb` only lists the map (see `BlueJay.LDtk.Pipeline.md`).

## Fields
An entity's or level's `Fields` are read the first time they are asked for. LDtk saves each value as JSON in its own shape, and `FieldReader` turns it into a typed field:
- `Int`, `Float`, `Bool`, `String`, `Color`, `FilePath`, `Point`: the matching field. Multi-line text is a `StringField` with new lines.
- `LocalEnum` and `ExternEnum`: an `EnumField` with the value (`Enum`), the enum's name (`EnumType`) and the tile LDtk shows for it, if any.
- `Tile`: a `TileField` with the tileset's texture and the tile's rectangle.
- `EntityRef`: an `EntityRefField` with the entity, its layer, level and world. They are null when the entity is not in the project.
- `Array<...>`: an `ArrayField` whose items are fields of their own.
- A field without a value is a `NullField` holding its LDtk type.

## Not supported yet
- Levels saved in their own files (`externalRelPath`) load with no layers.
- The level background image (`bgRelPath`, `__bgPos`) is read into the model but not exposed or drawn.
- An entity's `Tile` is stretched to its size; its definition's tile render mode (cover, fit inside, repeat and so on) is not applied.
