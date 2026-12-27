# BlueJay Steam Facepunch
Facepunch.Steamworks compiled for net8.0, as the base for `BlueJay.Networking.Steam`. The code comes from a git submodule at `external/Facepunch.Steamworks` and is not changed here. `lib/BlueJay.Steam.Facepunch/UPSTREAM.md` covers setup and updating.

## Why compile it here
Facepunch's NuGet package is from 2020, and its own projects target netstandard2.1 and net10.0. The submodule is outside `lib` because `PackNuget.ps1` packs every project in `lib` with a `<PackageId>`, and one of Facepunch's projects has one.

## Two versions of one assembly
Facepunch fixes the platform when it is compiled: the name of the native library and how the callback structs are packed. The wrong version would misread Steam's data, so there are two, both named `Facepunch.Steamworks.dll`.
- **Windows:** win-x64, packing 8, `steam_api64.dll`.
- **Posix:** linux-x64, linux-arm64, osx-x64 and osx-arm64, packing 4, `libsteam_api`.

A normal build makes the version for the `RuntimeIdentifier`, or for the machine building it when there is none, and puts the native file next to the exe. Any other runtime is a build error. A library between this project and a game must set `<IsRidAgnostic>false</IsRidAgnostic>`, or publishing for another system will use the version for the build machine.

## The package
- `ref/net8.0`: what games compile against.
- `runtimes/<runtime>/lib/net8.0`: the version for that runtime.
- `runtimes/<runtime>/native`: Steam's native file.

There is no `lib` folder, as no version works everywhere. Debug symbols are embedded in the assemblies, because a symbol package cannot hold two versions of the same one.

## Rules
- Do not use Facepunch's own NuGet package in the same game, it would be a second copy of the same classes.
- `SteamClient.Init` runs callbacks on a background loop by default. Pass `asyncCallbacks: false` and call `SteamClient.RunCallbacks()` from the game thread.
