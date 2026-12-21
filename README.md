# SunNet

Write mods for the [PC port of Super Mario Sunshine](https://github.com/chasem-dev/sms-pc-port) in C#.

```csharp
public sealed class HighJumpMod : Mod
{
    private readonly Setting<float> _strength = Settings.Number("strength", "Strength", 1.5f, min: 1, max: 3);

    protected override void OnLoad()
    {
        Events.PlayerJump += e => Player.Velocity = e.Velocity with { Y = e.Velocity.Y * _strength };
        Events.PlayerDamage += e => e.Amount = 1;
    }
}
```

**[Getting started](docs/getting-started.md)** makes a first mod and shows what a mod can do.
SunNet is in development: see the [roadmap](docs/roadmap.md) for what is there and what is next.

- **Scripts load again as you save them**, while the game runs, and show their errors over it.
- **Finished mods are native libraries** of about 1 MB, 3 with the game's own classes: players install nothing but the mod.
- **Everything the game's mod API has**: 76 events, Mario, the camera, drawing, settings, water, models, multiplayer.
- **The game's own classes**, in C#: read them, call them, derive from them, and [make actors the game never had](docs/game-objects.md).
- **Hooks**: a method of yours before, after or in place of [12,400 functions of the game](docs/hooks.md), with one attribute.
- **Your exceptions never close the game**, and `await` comes back to its thread.
- **[samples/AirJump](samples/AirJump/AirJumpMod.cs)** is a whole mod to read and play, [samples/Glide](samples/Glide/main.cs) a script, [samples/Buddy](samples/Buddy/Buddy.cs) a new actor, and [samples/TimeStop](samples/TimeStop/main.cs) stops time with two hooks.

What the library has no easy way for is in `SunNet.Native`: every function of the mod API, as in C.

## Work on SunNet

| Folder | |
| --- | --- |
| `src/SunNet` | The library. `Native` is the mod API as in C, `Hosting` what runs a mod. |
| `src/SunNet.Engine` | The game's own classes. `Generated` is all of them, `Symbols` reads the game's debug information, `Machine` writes the code of the hooks. |
| `src/SunNet.Generators` | Writes the functions the game calls into each mod, notes what its classes override, and writes its hooks. |
| `src/SunNet.Scripting` | Compiles the scripts and loads them again. Runs on the .NET that `SunNet.Host` carries. |
| `src/SunNet.Host` | The mod that starts .NET in the game for the scripts. |
| `templates` | The projects `dotnet new sunnet-mod` and `dotnet new sunnet-script` make. |
| `samples` | Mods to learn from. |
| `tools/SunNet.EngineBindings` | Writes `src/SunNet.Engine/Generated` from the installed game. |
| `tools/SunNet.Bindings` | Writes every other `*.g.cs` file from `external/sms-mod-sdk/sms_mod.h`. Needs clang. |
| `tools/SunNet.GameRunner` | Runs the installed game unseen with given mods, away from the player's saves. |
| `tests/SunNet.Tests` | Layouts held to clang's, the runtime and the scripts against a fake game, the generators, and the game's classes against the installed game. |
| `tests/SunNet.SmokeMod` | A mod that checks SunNet inside the real game. |
| `tests/SunNet.SmokeEngine` | A mod that checks SunNet.Engine there. |
| `tests/SunNet.SmokeScript` | A script that checks the scripts there, and the edits made to it as it runs. |

```
dotnet run --project tools/SunNet.Bindings       # after a change of the header or of the generator
dotnet run --project tools/SunNet.EngineBindings # after an update of the game
dotnet test --project tests/SunNet.Tests
dotnet publish tests/SunNet.SmokeMod -c Release
dotnet run --project tools/SunNet.GameRunner -- <the folder publish names> --expect "SMOKE PASSED"
```

The scripts, with an edit that does not compile, then one that does:

```
dotnet publish src/SunNet.Host -c Release
dotnet run --project tools/SunNet.GameRunner -- <the folder publish names> tests/SunNet.SmokeScript/smoke-script --seconds 50 --edit "28 smoke-script/main.cs tests/SunNet.SmokeScript/edits/broken.cs" --edit "36 smoke-script/main.cs tests/SunNet.SmokeScript/edits/second.cs" --expect "SCRIPT SMOKE PASSED"
```

`--press "a@1400+10"` plays for you, and `--shots 1410` keeps the picture of a frame. The runner needs `SUNNET_DISC_IMAGE`, the path of your disc image of the game.

Commits follow [Conventional Commits](https://www.conventionalcommits.org). Generated files are never edited by hand.

## License

[MIT](LICENSE). The header of the mod API, in `external/sms-mod-sdk`, is under its own [MIT license](external/sms-mod-sdk/LICENSE). A mod you make with SunNet is yours, under the license you want.

SunNet is a fan project, and has no tie to Nintendo. It holds nothing of the game's files: you need your own copy of the game.
