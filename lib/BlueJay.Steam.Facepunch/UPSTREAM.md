# Facepunch.Steamworks
This project has no code of its own. It compiles the git submodule at `external/Facepunch.Steamworks`.

- **Repository:** https://github.com/Facepunch/Facepunch.Steamworks
- **Commit:** the one the submodule is on. It started at `306461178d` (2026-12-17, Steamworks SDK 1.65).
- **Licence:** MIT, packed as `licenses/Facepunch.Steamworks/LICENSE`. The native Steam files are Valve's and fall under the Steamworks SDK agreement.

## Setup
Run `git submodule update --init` after cloning. The checkout is about 390 MB, nearly all of it Steam client files for Facepunch's own tests.

## Updating
1. `git submodule update --remote external/Facepunch.Steamworks`
2. Build the solution and run the tests.
3. Run a program that connects to Steam and gets a callback, with the Steam client open. A wrong struct layout or a missing native function only shows up there.
4. Commit the submodule's new commit. To undo, check out the old one.

Do not edit files in the submodule. Send fixes to Facepunch, or point the submodule at a fork.
