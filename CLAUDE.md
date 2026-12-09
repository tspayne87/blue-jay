# Important
Agent should never leave the root folder of this project, if it needs to create files for temp purpose use the temp folder in this location.

# Main Purpose
This project is a framework for adding an ECS, Entity Component System, into MonoGame for use when creating games.

## Structure
Since this is a framework project all the NuGet packages exist in the lib folder, also refer to the architecture folder when determining how each of the projects should be handled.  Anything outside of the lib folder is for testing purpose for either unit testing or for building a common game project to test various feature in a real Monogame run.

## Generated temp files
File generated while agent is running needs to exist in the temp folder of this project and should not be removed.  They should also be label as what they are trying to accomplish and not random identifiers.  The files should not be deleted by the agent.