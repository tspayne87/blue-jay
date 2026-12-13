# BlueJay Common
The common library is meant to be a collection of systems and addons that can be used by any game.  They should only be very generic classes included into this library.

## Addons
Position, velocity, size, bounds, color, texture, sprite effects, sprite sheet, frame and debug addons. `VelocityAddon` is in units per second.

## Systems
- `RenderingSystem` draws entities with a position and a texture, using the color, size, sprite effects and sprite sheet frame addons when present, and the camera transform when an `ICamera` is registered. It skips the layers named by registered `SeparatelyDrawnLayer` singletons, which have draw systems of their own; the UI registers its layer this way.
- `VelocitySystem` moves entities by their velocity scaled by the frame time.
- `FrameUpdateSystem` advances sprite sheet frames, catching up when a frame took longer than one animation step.
- `FPSSystem` shows the frames drawn per second.
- `ClearSystem` and `ViewportSystem` clear the screen and report viewport changes.

## Input
`KeyboardSystem`, `MouseSystem`, `GamepadSystem` and `TouchSystem` turn MonoGame's input state into events. They only create events that have listeners, so polling input does not allocate. Each has a protected virtual `GetState` so tests can supply input.

- Keyboard: down and up when a key changes, press every frame a key is held.
- Mouse: down, up, move and scroll. The first frame and frames while the window is not focused are only recorded.
- Gamepad: button and trigger changes, stick moves, and `GamePadConnectionEvent` when a gamepad connects or disconnects. Held buttons are released before the disconnect event.
- Touch: every finger is tracked by its id.
