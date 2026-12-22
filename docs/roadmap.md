# Roadmap

The three stages are complete. What comes next is what mods need.

## Stage 1: the game's mod API

- [x] Every table, struct and enum of mod API 1.9, checked against the C header and in the game
- [x] The 76 events, with what may be changed and cancelled
- [x] Mods as native libraries, exceptions kept from the game, `await` on the game's thread
- [x] An easy C# API over the 231 functions: player, camera, drawing, input, settings, files, net, world, water, actors, models, levels, solid bodies
- [x] Custom events and services between mods
- [x] A project template and a first playable example
- [x] Scripts: `.cs` files compiled and reloaded while the game runs
- [x] Mods made with API 1.9 load in games of API 1.8, and are told what those lack

## Stage 2: the game's own objects

- [x] The game's classes, fields and functions in C#, found by name in the player's build
- [x] Classes of a mod that derive from the game's, and override its virtual functions
- [x] New actors in the stage, and in place of those the levels name
- [x] All of it in scripts too

## Stage 3: hooks

- [x] C# before, after or in place of 12,400 of the game's functions, by their names: `[Hook]`
- [x] Several mods on one function, in a clear order, and hooks that go with their mod
- [x] The build says when the game has copies of a function that a hook does not reach
- [x] All of it in scripts too

## Known limits

- The header calls `WATER_LAND` cancellable, but the game ignores the answer in API 1.9: the event has no `Cancel`.
- What the header calls the floor below Mario is three heights in the game: `Player.FloorHeight` and `Player.WaterHeight` tell them apart.
- The commands of `Net` are tested without a multiplayer game: what they send is checked, not yet what players see.
- `SolidBody` carries Mario up and down only: what slides goes from under him.
- Each version of a script stays in memory until the game closes: the game may still hold an address in it. It is small, and only making a script does it.
- Scripts cannot use NuGet packages.
- The game's own objects may change with any update of the game. What is gone is told by name.
- A hook does not reach the copies of a function that the game's compiler wrote inside of others, and takes a whole function, never the middle of one. See [hooks](hooks.md).
- .NET 11.0.1 fails to make a native mod that reads or writes a static `Vector3` field: "Code generation failed for method". Keep it in the mod's class.
- Only the functions of the first line of base classes can be overridden, and only virtual ones.
- Only Windows x64 is tested. Linux and macOS mods have to be published on those systems.
