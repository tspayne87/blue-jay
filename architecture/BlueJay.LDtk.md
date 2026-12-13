# BlueJay LDtk
This project is meant to integrate with the LDtk editor, the main purpose of this project is to be a mirror to how LDtk creates its elements but make it easier to traverse down the JSON object.  This framework makes it easier to work with the schema instead of having to do lookup constantly to find elements in the schema itself.  It will also fire off various events to trigger when the data points are included into the system.  It will also load internal embedded and not embedded graphics that the ldtk editor uses when building out the structure for the game itself.

## JSON Schema
The LDTK schema comes from the ./ldtk.schema.json file when data needs to be updated.