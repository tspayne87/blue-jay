# BlueJay UI Component
This project is meant to build on top of what was done in the BlueJay.UI framework, where it takes the elements and wraps in a component/view logic.  This is similar to frameworks like VueJS in the Browser.  It creates a basic HTML language that can create elements based on how the language is configured like the DOM works in the browser.  It also keeps track of various reactive elements where the user just needs to update a property and the framework will handle updating the UI based on the change to the property

## JayTML
JayTML is a very basic idea of an xlm parser that will create all the elements from the BlueJay.UI framework and bind the component given to it so that it can react to changes on the fly.

- `AddComponentUI()` on the service collection is required. It registers the template cache and the node services, and calls `AddUI()`.
- **Nodes get their services through their scope.** Nodes are built per use with `new`, so they cannot have services injected. Instead the view's `NodeServices` (scoped) is injected once with the element factory, event queue, screen, content manager and component factory, and every `NodeScope` carries it. Components are created by `UIComponentFactory`, the one place that builds objects through the service provider, since a component's type is only known from its template.
- **Each template is parsed once.** Parsing a template lexes it and compiles its expressions. That result does not depend on the component instance, since the compiled expressions take the component as a parameter. `JayTMLTemplateCache`, a singleton, keeps the parsed element tree per component type and template. Every use of a component builds only its own nodes and scope from it.
  - Elements hold no instance state. Nodes copy their attribute lists, and styles written where a component is used are merged into a copy of its root's style attribute, so one use never changes another.
- **Building a component repeats no reflection.** Its props, provided and injected members and its constructor factory are worked out once per component type (`ComponentTypeInfo`), and each template node finds its `for`, `if`, `ref`, style and event attributes once rather than for every element it builds. Reactive text goes through `IUIEntityFactory.SetText`, so a changed text that keeps its size lays nothing out.
- **Styles need no reflection while building.** Each style item gets a setter delegate when the template is parsed. Nine patches are made once per texture and shared by every element that uses them.

## Reactivity
This project exposes various reactive properties to listen on when the values changes so that the UI can change when it does.

`ReactiveCollection` events carry the `Index` of the item that changed: `Add` and `Insert` report an add, `RemoveAt` and `Remove` a remove, and setting an item an update. `Clear` and setting `Value` have no index.

**A `for` over a reactive collection is patched, not rebuilt.** When the change has an index and is about the list being looped over, only that item's elements are built, removed or rebuilt, and the other items keep their elements. Anything else rebuilds the whole loop: a change with no index, or a change to something else the loop reads (such as the `Count` in `0..{{Count}}`). New items are placed among their siblings in the element tree, and the loop keeps its list of elements in step instead of rebuilding it.

**Element order.** New elements join the end of their parent's lineage children, so an element added by an `if` or a `for`, or into a slot, can land after siblings that come later in the template. `AddUIComponentSystems()` registers the order listener: every element that got new children is remembered by `NodeOrderService`, and once a frame each of them has its lineage children put in template order, walking only its own children. Adding a row to a long list therefore costs about the same as adding one to a short list. When an order changes, a layout of that element's tree is requested.

Every subscription the UI makes belongs to an element and is disposed with it. An `if` or `for` watches its values for the element it generates into, so when an outer `if` hides or an outer `for` rebuilds, the inner ones stop watching too. Disposed elements also leave their parent's children.

## Common Components
This project also addes in basic common components that can be included into projects.

## Possible Future Features
This is a list of posible feature that could come to the UI component system

- state styles (pressed, focused, disabled)
- overflow and clipping
- flex-style stacking
- min/max sizes and margin
- keyboard and gamepad navigation
- UI scaling
- themes
- rich text
- a visible flag
- debug tooling