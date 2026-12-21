# SunNet

Write mods for the [PC port of Super Mario Sunshine](https://github.com/chasem-dev/sms-pc-port) in C#.

```csharp
public sealed class HelloSunshineMod : Mod
{
    protected override void OnLoad()
    {
        Log.Info("Hello, Isle Delfino!");
        Events.PlayerJump += e => Log.Info($"{e.Status} from {e.Position}");
        Events.PlayerDamage += e => e.Amount = (e.Amount + 1) / 2;
    }
}
```

SunNet is in development: see the [roadmap](docs/roadmap.md) for what is there and what is next.

## Make a mod

A mod is a class library with one class deriving from `Mod`, and a `mod.ini` beside its project:
[samples/HelloSunshine](samples/HelloSunshine) is one. It becomes a native library, so players install nothing but the mod.

You need Windows, the [.NET 11 SDK](https://dotnet.microsoft.com/download) and the C++ tools of Visual Studio (for NativeAOT).

```
dotnet publish samples/HelloSunshine -c Release
```

The last line of the output names the mod's folder. Copy it to the game's `mods` folder, or add
`-p:SunNetModsFolder=<the game's mods folder>` to have it put there.

Things to know:

- **Events are good for the call only.** Copy what you keep. Objects of the game are good until the stage changes.
- **The game has one thread.** What follows an `await` in a handler comes back to it; elsewhere use `GameThread.Post`.
- **Exceptions never reach the game.** They are logged under the mod's id, and the game goes on.
- **What the library has no easy way for yet** is in `SunNet.Native`: every function of the game's mod API, as in C.

## Work on SunNet

| Folder | |
| --- | --- |
| `src/SunNet` | The library: events, log, the game's thread, the native layer. |
| `src/SunNet.Generators` | Writes the functions the game calls into each mod. |
| `tools/SunNet.Bindings` | Writes every `*.g.cs` file from `external/sms-mod-sdk/sms_mod.h`. Needs clang. |
| `tools/SunNet.GameRunner` | Runs the installed game unseen with given mods, away from the player's saves. |
| `tests/SunNet.Tests` | Layouts held to clang's, the runtime against a fake game, the generator. |
| `tests/SunNet.SmokeMod` | A mod that checks SunNet inside the real game. |

```
dotnet run --project tools/SunNet.Bindings       # after a change of the header or of the generator
dotnet test --project tests/SunNet.Tests
dotnet publish tests/SunNet.SmokeMod -c Release
dotnet run --project tools/SunNet.GameRunner -- <the folder publish names> --expect "SMOKE PASSED"
```

The runner needs `SUNNET_DISC_IMAGE`, the path of your disc image of the game.

Commits follow [Conventional Commits](https://www.conventionalcommits.org). Generated files are never edited by hand.
