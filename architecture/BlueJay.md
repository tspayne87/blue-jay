# BlueJay Base Project
This is the base project that other developers will pull from to include the BlueJay framework.  Its main purpose is to add in utility classes as well as the common game related classes like views and event listeners for the BlueJay runtime.  It also includes the ComponentSystemGame which is the main entry class for a BlueJay game.

## Concepts
Entities are created by using the extension methods on the service provider class and components have been renamed to Addon, which can only be structs, and lastly system are always just systems.  The systems will inject queries of entities into their class at runtime and the query will change every call in case more entities meat the query criteria.  Systems can only implement either the IDraw or IUpdate interfaces to be auto included for those events.

## ComponentSystemGame
This class is meant to replace the inherited Game class since it acts as the Game class itself and creates the DI, Dependency Injection, from .NET Framework to add seperation from the Systems and Services used in the game.

## Event Listeners
The basic event listeners used by the game class itself to go through all the systems for each event that was triggered.  For instance the Update/Draw events.  The Update event is meant to handle update operations before the draw occurs on the screen.  And the Draw handles all the drawing events meant for the screen itself.

## Views
The views are the set of different configurations for the current state of the game.  A view is meant to contain a collection of systems, instances of entities, and components assigned to those entities.  This area is where the scoped is used for DI.