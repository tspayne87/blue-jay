# BlueJay Framework
The BlueJay framework is an ECS, Entity Component System, built around DI, Dependency Injection.  It is meant
to help with making games easier to develop in the MonoGame framework.  It is also a suite of tools to help with
various aspects of creating a game.  Most of the core of the framework is stable and should not be changed

## Packages
| Package | What it is for |
| --- | --- |
| BlueJay | The game and its views, start with this one |
| BlueJay.Core | Helpers for math, fonts and drawing |
| BlueJay.Component.System | Entities, addons, systems and queries |
| BlueJay.Events | The event queue and its listeners |
| BlueJay.Common | Addons, events and systems most games need |
| BlueJay.UI, BlueJay.UI.Component | User interfaces |
| BlueJay.LDtk | Levels made with LDtk |
| BlueJay.Networking | Multiplayer: messages between players are events. Needs one of the next two to connect |
| BlueJay.Networking.LiteNetLib | Direct connections by IP address |
| BlueJay.Networking.Steam | Steam: multiplayer, invites, stats, friends, leaderboards and cloud saves |

The documentation is at https://bluejaycs.org/

## Building
The Steam library is built from a git submodule, get it before building the solution:
```bash
git submodule update --init
```
