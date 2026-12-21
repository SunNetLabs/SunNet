# Roadmap

SunNet stays private until its three stages are complete.

## Stage 1: the game's mod API

- [x] Every table, struct and enum of mod API 1.8, checked against the C header and in the game
- [x] The 76 events, with what may be changed and cancelled
- [x] Mods as native libraries, exceptions kept from the game, `await` on the game's thread
- [ ] An easy C# API over the 196 functions: player, camera, drawing, input, settings, files, net, world, water, actors, models
- [ ] Custom events and services between mods
- [ ] A project template and a first playable example
- [ ] Scripts: `.cs` files compiled and reloaded while the game runs
- [ ] Mod API 1.9, once it is released

## Stage 2: the game's own objects

- [ ] Trial: read a field of `TMario` and call one of its methods from C#
- [ ] The game's classes, found by name in the player's build

## Stage 3: hooks

- [ ] Run C# before, after or in place of the game's functions

## Known limits

- The header calls `WATER_LAND` cancellable, but the game ignores the answer in API 1.8: the event has no `Cancel`.
- Only Windows x64 is tested. Linux and macOS mods have to be published on those systems.
