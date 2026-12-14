# BlueJay LDtk Pipeline
This project plugs into the MonoGame content pipeline so an LDtk project (`.ldtk`) can be built into content and loaded at runtime with `ILDtkService.LoadFile` from `BlueJay.LDtk`.

## Using it
Reference the built `BlueJay.LDtk.Pipeline.dll` from the content project and add the `.ldtk` file:

```
/reference:..\..\lib\BlueJay.LDtk.Pipeline\bin\Debug\net8.0\BlueJay.LDtk.Pipeline.dll

#begin SampleMap.ldtk
/importer:LDtkContentImporter
/processor:LDtkContentProcessor
/processorParam:BuildTilesets=True
/build:SampleMap.ldtk
```

The sample app's game project also has a project reference to the pipeline (`ReferenceOutputAssembly="false"`), so the dll is built before the content.

## Steps
- **`LDtkContentImporter`** reads the `.ldtk` file and checks that it is JSON. An empty file or bad JSON fails the build with `InvalidContentException`, naming the file.
- **`LDtkContentProcessor`** keeps the JSON as it is (`LDtkData`). With `BuildTilesets` on (the default) it also builds every tileset image the project points to, so tilesets do not need their own entries in the content project:
  - each image is built once, with the default texture settings (magenta color key, premultiplied alpha);
  - it is named the way `BlueJay.LDtk` loads it: its path relative to the content folder, without the extension (`../Art/tiles.png` from `Maps/World.ldtk` is `Art/tiles`);
  - embedded atlases (LDtk's own icons) have no file and are skipped;
  - a missing image, or one outside the content folder, is skipped with a warning in the build log.
  Turn `BuildTilesets` off to build the tilesets yourself, such as with other texture settings; add them under the same names.
- **`LDtkContentTypeWriter`** writes the JSON into the `.xnb`, and names `BlueJay.LDtk.LDtkContentTypeReader` as its reader. The JSON is only parsed at runtime.

## Notes
- The project uses `System.Text.Json` (from .NET) for the check, so the content builder does not need any other dll next to it.
- The MonoGame packages are private: the NuGet package does not pull them into a game, which already has its own.
- Not built yet: level background images (`bgRelPath`) and levels saved in their own files (`externalRelPath`). `BlueJay.LDtk` does not read either yet.
