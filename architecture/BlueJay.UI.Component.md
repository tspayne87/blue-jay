# BlueJay UI Component
This project is meant to build on top of what was done in the BlueJay.UI framework, where it takes the elements and wraps in a component/view logic.  This is similar to frameworks like VueJS in the Browser.  It creates a basic HTML language that can create elements based on how the language is configured like the DOM works in the browser.  It also keeps track of various reactive elements where the user just needs to update a property and the framework will handle updating the UI based on the change to the property

## JayTML
JayTML is a very basic idea of an xlm parser that will create all the elements from the BlueJay.UI framework and bind the component given to it so that it can react to changes on the fly.

## Reactivity
This project exposes various reactive properties to listen on when the values changes so that the UI can change when it does.

Every subscription the UI makes belongs to an element and is disposed with it. An `if` or `for` watches its values for the element it generates into, so when an outer `if` hides or an outer `for` rebuilds, the inner ones stop watching too. Disposed elements also leave their parent's children.

## Common Components
This project also addes in basic common components that can be included into projects.