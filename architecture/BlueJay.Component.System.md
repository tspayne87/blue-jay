# BlueJay Component System
This project is the main core of the BlueJay framework it has the classes that handle the ECS classes.

# Systems
Systems are the main implementation of the framework, this is where most of the logic will be when moving entities around on the screen, the idea with them is there are multiple systems that handle say gravity that its only purpose is to move an entity down on the screen in a constant way.  Also, there might be a CollisionSystem that will detect collisions and fire out events based on those collisions.

# Addons
Addons are the location in where the data is stored for the entities, for instance a PositionAddon keeps track of the position of the entity in the game space and say the ColorAddon will keep track of the current color the addon will need to mix to create the image on the screen

# Entities
Entities are a collection of addons that exist in the system, this is the bridge between Addon -> System.  Each addon is meant to pass its addons by value hence the struct idea so that the user is forced to update the addon before the change occurs.  Do not want to get into a state where an addon is changed in a system and the entity changes position if the system did not explitily update the addon on the entity itself.

- `GetAddon<T>` returns a copy, change it and call `Update` (or `Upsert`) to store it. `Upsert` returns true when the addon was added and false when an existing one was updated.
- `GetAddon<T>` returns `default` when the addon is missing. Debug builds write a warning once per addon type per entity; use `TryGetAddon<T>` when the addon may be missing.
- Finding an addon is a direct index lookup, reading and updating addons does not allocate.
- `AddAddonEvent`, `UpdateAddonEvent` and `RemoveAddonEvent` are only created when something listens for them.

# Layers
Every entity lives in exactly one layer, layers are drawn and updated in weight order. The layer is set when the entity is added and can only change through `provider.MoveEntity(entity, layer)`, so the layer collection always knows where an entity is. `RemoveEntity` and `ClearEntities` dispose the entities they remove.

# Queries
Queries (`IQuery`, `IQuery<T1, ...>`) are injected into systems and walk every layer for entities that have all the requested addons. Walking a query does not allocate. Entities can be added or removed while a query is being walked: removed entities leave an empty slot that is skipped and cleaned up once nothing is walking the layer, so no entity is skipped.

# Testing
`KeyHelper.SetNext` resets the addon keys for tests. Addon keys are bit masks and can change between tests, the index used to find an addon's slot is fixed per type and never reset.