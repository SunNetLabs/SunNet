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

- **Mods are native libraries** of about 1 MB: players install nothing but the mod.
- **Everything the game's mod API has**: 76 events, Mario, the camera, drawing, settings, water, models, multiplayer.
- **Your exceptions never close the game**, and `await` comes back to its thread.
- **[samples/AirJump](samples/AirJump/AirJumpMod.cs)** is a whole mod to read and play.

What the library has no easy way for is in `SunNet.Native`: every function of the mod API, as in C.

## Work on SunNet

| Folder | |
| --- | --- |
| `src/SunNet` | The library. `Native` is the mod API as in C, `Hosting` what runs a mod. |
| `src/SunNet.Generators` | Writes the functions the game calls into each mod. |
| `templates` | The project `dotnet new sunnet-mod` makes. |
| `samples` | Mods to learn from. |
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

`--press "a@1400+10"` plays for you, and `--shots 1410` keeps the picture of a frame. The runner needs `SUNNET_DISC_IMAGE`, the path of your disc image of the game.

Commits follow [Conventional Commits](https://www.conventionalcommits.org). Generated files are never edited by hand.
