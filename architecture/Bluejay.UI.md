# BlueJay UI
The bluejay UI is meant to allow for quick and easy creation of UI elements for games.  It gives a collection of service privider extension methods meant to add entities with various components attached to them.  It also handles a very basic styling system that is meant to change how each element looks.  UI elements will act similarly to how the DOM works in the browser.

## Setup
- `AddUI()` on the service collection registers the `UIService` and the per-view layout, pointer and element factory services. It is required.
- `AddUISystems()` adds layout, `AddUIRenderSystems()` draws the UI, and `AddUIMouseSupport()`, `AddUITouchSupport()` and `AddUIKeyboardSupport()` add input.
- A view that shows UI needs `AddUIRenderSystems()`, which draws everything on the UI layer: backgrounds, nine patches, images, sprites and text. `AddUI()` registers a `SeparatelyDrawnLayer` for the UI layer, so the common `RenderingSystem` skips UI elements and nothing is drawn twice in views that run both. Register the UI renderer after the game's renderers so the UI is drawn on top.

## Elements
Elements can be added into each other and need to know about their children as well as the child knowing about its parent.  Elements will be styled with vary basic styles see the style class in the project for more details.

- Elements are entities on the `UI` layer with a `LineageAddon` for the parent and children.
- Add them with `AddContainer`, `AddText` and `AddUITexture`.
- Change a text element's text with `SetText`. When the new text keeps the element the same size (a fixed height, or the same number of lines), only that text is refitted and placed at the next update; nothing else is laid out. Otherwise its tree is laid out.
- Remove them with `RemoveUIEntity`. It removes the children as well, detaches the element from its parent, and clears focus and pointer capture. The UI makes no textures of its own, so nothing is disposed: textures loaded from content (images, sprites, nine patches) are left to the content manager.
- All of these live on `IUIEntityFactory` (scoped, registered by `AddUI()`). Classes take it in their constructor; the `IServiceProvider` extensions of the same names are shortcuts to it for view setup code.
- `AddUI()` only uses `TryAdd`, so calling it more than once is safe. None of the UI services need a graphics device, so tests with the mock game can build them.
- An inactive element is `display: none`: it takes no grid cell and no height.

## Styles
A `Style` holds sizes, padding, grid settings, offsets, alignment, colors and fonts. Values come from three places:
- **Text properties** (font, texture font, text color, text align) are inherited down the element tree.
- **`Style.Parent`** lets a style fall back to another style.
- **The hover style** (`ChildStyle`) is used while the pointer is over the element, and falls back to the base style for anything it does not set. It is optional: elements without one keep `StyleAddon.HoverStyle` null and look the same while hovered. A hover style that only changes `TextColor` or `BackgroundColor` is repainted without a layout.

Elements are placed on a grid. `GridColumns` and `ColumnGap` belong to the parent, and `ColumnSpan` and `ColumnOffset` to the child. `ColumnOffset` skips cells, and the skipped cells flow on to the next row, so an offset that reaches the end of a row works as a line break.

## Layout
Layout is done by one service per view, `UILayoutService`.

**When it runs.** A `UIUpdateEvent` only asks for a layout. The layout then runs at most once per frame, from `UILayoutSystem`, when one of these happened:
- a layout was asked for;
- an element was added, removed, shown or hidden;
- the pointer started or stopped hovering an element whose hover style changes more than colors (sizes, padding, fonts, z-index and the like);
- a reactive style binding in UI.Component changed.

Nothing is checked each frame: added, removed, shown and hidden elements are reported by the core's `LayerChangeEvent` and `ActiveChangeEvent`, so a UI that does not change costs nothing. The first frame always lays out. An element removed in any way (`RemoveUIEntity` or the core's `RemoveEntity`) stops being drawn and hit tested right away.

**How it runs.** It flattens the active element trees into tree order. Then it runs ordered steps over that list:
1. grid cells;
2. widths;
3. fixed and percentage heights;
4. text fitting;
5. content heights, children before parents;
6. stretch;
7. percentage heights again, now that every parent has its final height;
8. positions.

Every step is linear in the number of elements. Work siblings share, such as the stretch share and the top of each row, is worked out once per parent, so a parent with thousands of children stays cheap.

It writes `BoundsAddon` (relative to the parent's content area) and `PositionAddon` (screen position), and keeps the draw order.

**What gets redone.** Element trees (a root and everything under it) do not affect each other, so only the trees that changed are laid out:
- A request that names an element lays out that element's tree. The other trees keep their layout. Adding, removing, showing and hiding an element, a hover style that changes the layout, and UI.Component's reactive changes all name their element. So does a `UIUpdateEvent` with `Element` set.
- A request with no element (`UIUpdateEvent` without `Element`), or a new size, lays out every tree.
- The draw order is rebuilt across all trees only when a root was added, removed, shown or hidden, or when a laid out tree's elements or z-indexes changed. A text change in a small HUD tree next to a large menu costs about 0.01 ms instead of a full layout.

Within a tree that is laid out, work is only redone when its inputs changed:
- the text fit, when the text, width or font changes.

Layout nodes are pooled and reused, so a layout makes almost no garbage.

Layout does not draw text. It places it: the fitted text, its offset inside the element (after padding and `TextAlign`, on whole pixels), its inherited color and its font go on the `TextAddon` for the renderer.

**Looks only hover.** When hovering changes only colors or the nine patch, the mouse move listener calls `UILayoutService.Repaint` instead of asking for a layout. Background colors and nine patches are read while drawing, and `Repaint` passes the new text color down to the text under the element. `UILayoutService.ChangesLayout` decides which it is.

## Rendering
`UIRenderingSystem` draws in the layout's draw order: tree order, stably sorted by `ZIndex`. Each element draws its background, then its image or sprite, then its text. It draws with point sampling, so scaled texture fonts stay sharp.
- A plain `BackgroundColor` is one rectangle per frame.
- Text is drawn straight to the screen each frame from what layout placed. No element holds a texture for its text, and nothing has to be redrawn when the graphics device is reset.
- A nine patch is drawn straight from its texture each frame with `DrawStretchedNinePatch`: nine draws at any size. The corners keep their size, and the edges and middle stretch. With point sampling this looks the same as tiling for patches whose edges and middle do not change along their length (all the sample patches). A patch with a pattern along its edges would look stretched. No element holds a texture for its background, and nothing is lost when the graphics device is reset.

## Events
The ui will mainly listen to interaction events like mouse clicks or touch presses as well as keyboard events.

Mouse and touch go through one `UIPointerRouter`, so they behave the same.

- **Hit testing** goes through the draw order top-most first, so a higher `ZIndex` wins. Text is never the target: a pointer over text lands on the element holding it.
- **Bubbling.** Mouse and touch down, move and up, and `SelectEvent`, go to the target element and then to each of its parents. A listener stops the bubble by stopping propagation; an `@Event` handler in UI.Component does this by returning false.
  - `FocusEvent`, `BlurEvent`, `MouseEnterEvent` and `MouseLeaveEvent` do not bubble.
  - `HoverEvent` is sent to the hovered element and to each of its parents.
  - Hover is tracked as a chain: the element under the pointer and its parents. A move compares the new chain with the last one, so it costs the depth of the tree, not the number of elements. `MouseLeaveEvent` goes innermost first; a hidden element gets it on the next move, a removed one does not get it at all.
- **Pointer capture.** Pressing an element captures the pointer (`UIService.PointerCapture`). Until the pointer is released, its moves and release go to that element, wherever the pointer is, so drags keep working. Capture ends on release, or when the element is removed or hidden. `CapturePointer` and `ReleasePointerCapture` hand it over or drop it.
- **Clicks and focus.** A `SelectEvent` fires on release when the pointer is released on the pressed element or inside it. Focus moves to the clicked element. Any other press and release blurs the focused element.
- **Touch** on the UI is not passed on to the game underneath it.
- **Element events arrive immediately.** They are sent with `IEventQueue.DispatchEventNow`, in the same frame as the input.
  - A listener with a target only gets events sent to that element.
  - A listener added with a `null` target only gets the raw input.
  - A listener added with no target at all also gets every copy sent to an element along the bubble.
