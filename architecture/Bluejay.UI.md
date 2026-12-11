# BlueJay UI
The bluejay UI is meant to allow for quick and easy creation of UI elements for games.  It gives a collection of service privider extension methods meant to add entities with various components attached to them.  It also handles a very basic styling system that is meant to change how each element looks.  UI elements will act similarly to how the DOM works in the browser.

## Elements
Elements can be added into each other and need to know about their children as well as the child knowing about its parent.  Elements will be styled with vary basic styles see the style class in the project for more details.

## Events
The ui will mainly listen to interaction events like mouse clicks or touch presses as well as keyboard events.