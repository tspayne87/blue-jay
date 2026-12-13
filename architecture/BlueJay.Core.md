# BlueJay Core
This project is meant to be a collection of helper classes and wrapper classes to make it easier for BlueJay to unit test itself as well as give some common extension methods to help with interacting with those monogame classes.

## Containers
MonoGame's graphics classes can not be created without a graphics device, so BlueJay talks to them through containers: `ISpriteBatchContainer`, `IGraphicsDeviceContainer`, `ITexture2DContainer`, `IRenderTarget2DContainer` and `ISpriteFontContainer`. Tests mock the interfaces. `ContentExtensions.AsContainer` wraps a loaded MonoGame object.

- `ISpriteBatchContainer` adds helpers on top of `SpriteBatch`: sprite sheet frames (`DrawFrame`), nine patches, lines, rectangles and texture fonts. Its default layer depth is 0, the same as MonoGame.
- `ITexture2DContainer` is disposable and disposes the texture it wraps.

## Helpers
- `Camera` (`ICamera`) turns a position and zoom into a transform, cached until either changes, and converts between screen and world positions.
- `DeltaService` (`IDeltaService`) holds the milliseconds since the last frame.
- `TextureFont` draws text from a texture laid out in rows and columns of letters, letters are found in either case.
- `NinePatch` splits a texture into nine equal pieces so it can be stretched without stretching its corners. `ISpriteBatchContainer` draws it two ways: `DrawNinePatch` tiles the edges and middle (one draw per tile), and `DrawStretchedNinePatch` stretches them (nine draws at any size). `NinePatch.GetStretchedPieces` works out the stretched pieces, shrinking the corners when the area is smaller than two of them.
- `Size`, `RectangleHelper`, `RectangleExtensions`, `ColorExtensions`, `RandomExtensions` and `MathUtils` are small value helpers. `MathUtils` was named `MathHelper` but clashed with MonoGame's `MathHelper`, the old name is kept as obsolete for now.
