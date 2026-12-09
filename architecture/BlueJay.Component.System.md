# BlueJay Component System
This project is the main core of the BlueJay framework it has the classes that handle the ECS classes.

# Systems
Systems are the main implementation of the framework, this is where most of the logic will be when moving entities around on the screen, the idea with them is there are multiple systems that handle say gravity that its only purpose is to move an entity down on the screen in a constant way.  Also, there might be a CollisionSystem that will detect collisions and fire out events based on those collisions.

# Addons
Addons are the location in where the data is stored for the entities, for instance a PositionAddon keeps track of the position of the entity in the game space and say the ColorAddon will keep track of the current color the addon will need to mix to create the image on the screen

# Entities
Entities are a collection of addons that exist in the system, this is the bridge between Addon -> System.  Each addon is meant to pass its addons by value hence the struct idea so that the user is forced to update the addon before the change occurs.  Do not want to get into a state where an addon is changed in a system and the entity changes position if the system did not explitily update the addon on the entity itself.