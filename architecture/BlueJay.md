# BlueJay Base Project
This is the base project that other developers will pull from to include the BlueJay framework.  Its main purpose is to add in utility classes as well as the common game related classes like views and event listeners for the BlueJay runtime.  It also includes the ComponentSystemGame which is the main entry class for a BlueJay game.

## Concepts
Entities are created by using the extension methods on the service provider class and components have been renamed to Addon, which can only be structs, and lastly system are always just systems.  The systems will inject queries of entities into their class at runtime and the query will change every call in case more entities meat the query criteria.  Systems implement `IUpdateSystem`, `IDrawSystem` or both to be called for those events.

## ComponentSystemGame
This class is meant to replace the inherited Game class since it acts as the Game class itself and creates the DI, Dependency Injection, from .NET Framework to add seperation from the Systems and Services used in the game.

## Event Listeners
The basic event listeners used by the game class itself to go through all the systems for each event that was triggered.  For instance the Update/Draw events.  The Update event is meant to handle update operations before the draw occurs on the screen.  And the Draw handles all the drawing events meant for the screen itself.

## Views
The views are the set of different configurations for the current state of the game.  A view is meant to contain a collection of systems, instances of entities, and components assigned to those entities.  This area is where the scoped is used for DI.

Each view owns a DI scope, created when the view is initialized and disposed with the view, so scoped services such as the event queue, layers and systems are released when a view goes away. The `ViewCollection` disposes every view when the game is disposed, and setting the view that is already current does nothing.

## Systems
Systems are added to a view with `provider.AddSystem<T>()` and removed with `provider.RemoveSystem<T>()`. The view keeps the update subscription for each system so removing it stops its updates. Systems are created through DI, so a constructor parameter with a default value (for example `ICamera? camera = null`) is optional.

## Time
`IDeltaService.Delta` is the milliseconds since the last frame as a `float`, taken from `GameTime.ElapsedGameTime.TotalMilliseconds`. Use it for anything that moves or counts down so the game behaves the same at any frame rate.

## Rules
- Classes get their services through their constructor and never look them up from `IServiceProvider`. The provider is only used by the `IServiceProvider` extension shortcuts, by view and game setup (`ConfigureProvider`), and to create objects whose constructor also takes runtime arguments (`ActivatorUtilities`, as with systems, views, layers and UI components).
- The game, views and event queue run on the main thread only.
- `ComponentSystemGame` registers itself as both its own type and `Game`, so libraries that do not reference this project can still check `Game.IsActive`.