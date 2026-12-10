# BlueJay Moq
This is a testing library to add in basic moqs for each of the main components so that unit tests can be written without needing to create a monogame application properly.

## MockComponentSystemGame
Builds the same services a real game registers, with mocks for anything that needs a graphics device, and gives tests a view scope through `Provider`.

- `NextTick()` runs one frame of `DefaultFrameTime` (1/60 of a second), `NextTick(TimeSpan)` runs one frame of any length. Each tick advances the delta, then updates and draws.
- `Content` is a `MockContentManagerContainer`, add assets with `Add<T>(name, asset)` before the code under test loads them.
- `SpriteBatch` and `GraphicsDevice` are Moq mocks of the containers, verify draw calls against them.
- `Fonts` is the font collection, `AddTextureFont` adds a texture font backed by a mocked texture.

The input systems can be driven by subclassing them and overriding `GetState`, see `tests/BlueJay.Common.Test/InputSystemTests.cs`.
