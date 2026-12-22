# Getting started

This guide takes you from nothing to a mod running in the game, then shows what a mod can do.

## What you need

- Windows, and the PC port installed with [sms-launcher](https://github.com/chasem-dev/sms-launcher). The game must have mod API 1.8 or later: update it in the launcher if a mod says so.
- The [.NET 11 SDK](https://dotnet.microsoft.com/download).
- Visual Studio, or its Build Tools, with **Desktop development with C++**. .NET uses its linker to make the mod a native library.

A mod is made in one of two ways. Both have the same API:

| | [Script](#write-a-script) | [Native mod](#make-a-native-mod) |
| --- | --- | --- |
| What it is | `.cs` files the game compiles | A library you publish |
| To see a change | Save the file: the game loads it again as you play | Close the game, publish, start it |
| You need | The .NET SDK, and the C++ tools once, to make the mod that runs scripts | The .NET SDK and the C++ tools |
| Players need | The mod that runs scripts, about 50 MB | Nothing else |

Start with a script. Its class goes into a native mod as it is, the day you want to give it to players.

Players of a native mod need none of this: a mod is one file of about 1 MB (3 with the game's own classes), a `mod.ini`, and your images and sounds.

## Get SunNet

SunNet is not on nuget.org yet. Make its packages from the repository, and tell NuGet where they are:

```
git clone https://github.com/SunNetLabs/SunNet
cd SunNet
dotnet pack -c Release
dotnet nuget add source "%CD%\artifacts\dotnet\package\release" --name SunNet
dotnet new install SunNet.Templates@0.1.0-preview.1
```

`%CD%` is for the command prompt. In PowerShell, write `$PWD` instead.

## Write a script

Scripts are run by a mod, **C# Scripts**. Put it among the launcher's mods, once:

```
dotnet publish src/SunNet.Host -c Release -p:SunNetInstall=true
```

Then make a script there too, from the command prompt:

```
cd "%APPDATA%\sms-launcher\native-mods"
dotnet new sunnet-script -n CoolScript --modAuthor "Your name"
```

Start the game from the launcher: Mario's speed is on the left of the screen. Now open `CoolScript/main.cs`, change `"Speed: "` to something else, and save. The game says the script is loaded again, and shows your text.

- **A mistake does not stop the game.** The compiler's errors show over it, with their file and line, and the version before goes on until you correct them.
- **The new version starts afresh**, in `OnLoad`. What the old one had changed in the game with `Game.HideHud`, `Stage.SetViewDistance` and the like is put back, and its images and models are freed. What Mario had, his coins or his place, stays.
- **A thread of your own must stop in `OnUnload`.** Nothing else stops it.
- **A setting you take out of the code** stays in the Mods menu until the mod is switched off and on.
- **All the `.cs` files of the folder** are compiled together, those of its folders too. Images and sounds may be anywhere in it.
- `CoolScript.csproj` is for your editor, to complete and check what you write. The game does not read it: a package you add there is not found.

[samples/Glide](../samples/Glide/main.cs) is a script to play with: hold A as Mario falls.

## Make a native mod

```
dotnet new sunnet-mod -n CoolMod --modAuthor "Your name"
cd CoolMod
dotnet publish -c Release -p:SunNetInstall=true
```

`SunNetInstall=true` puts the mod among the launcher's. Start the game from the launcher: a counter of Mario's jumps is on the left of the screen, and the mod is in the Mods menu (F1).

Close the game before you publish again: Windows does not let go of a library in use.

| File | |
| --- | --- |
| `ModMain.cs` | The mod. A project has one class deriving from `Mod`. |
| `mod.ini` | What the game and the launcher show: name, version, author, description. |
| `CoolMod.csproj` | The project. `SunNetModId` is the mod's id: it names its folder and its settings, so do not change it later. |
| `assets/` | Make it for your images, sounds and data: it is copied beside the mod. |

To make a native mod of a script, put its `.cs` files in place of `ModMain.cs`.

To give your mod to someone, zip the folder that the last line of the output names.

## How a mod works

The game makes your class and calls `OnLoad`. There you say what you want to hear of. From then on, the game calls you.

```csharp
protected override void OnLoad()
{
    Events.StageStart += e => Log.Info($"Now in {Stage.Name}");
    Events.PlayerDamage += e => e.Amount = 1;
    Events.PlayerDeath += e => Sound.Play(SystemSound.Cancel);
}
```

Some events may be changed, as `Amount` above. Some may be refused, with `e.Cancel()`: only where the game really does as it is told.

Four rules:

- **An event is good for the call only.** Copy what you want to keep.
- **An object of the game is good until the stage changes.** Do not keep a `GameObject` past that.
- **The game has one thread, and SunNet works on it only.** After an `await` in a handler you are back on it. From a thread of your own, use `GameThread.Post`.
- **Keep what your mod knows in its class, not in static fields.** The player can switch a mod off and on in the Mods menu: the game makes a new one, but static fields stay as they were.

An exception in your code never closes the game. It is written in the log, and the game goes on.

Three events do most of the work:

| Event | When | For |
| --- | --- | --- |
| `Events.Tick` | 30, 60 or 120 times a second while a stage is played, not while it is paused | moving things |
| `Events.Draw` | each frame | drawing over the game, and only there |
| `Events.Frame` | each frame, in menus too | the rest |

## What a mod can do

### Mario

```csharp
Player.Velocity = Player.Velocity with { Y = 50 };
Player.Health = Player.MaxHealth;
Player.Nozzle = Nozzle.Turbo;
Player.HasSunglasses = true;
if (Player.IsOnGround && !Player.IsOnYoshi)
{
    Player.SetStatus(MarioStatus.TripleJump);
}
```

Places are in the game's units: Mario is about 160 high. Speeds are in units a tick. Angles are in degrees: 0 faces +Z, 90 faces +X.

### Draw

Only in a handler of `Events.Draw`. The canvas is 480 high whatever the window's size.

```csharp
if (Draw.Panel(Anchor.TopRight, 160, 40) is { } panel)
{
    Draw.Rect(panel, Color.Black.WithAlpha(150));
    Draw.Text($"Coins: {Game.Coins}", new Vector2(panel.X + 10, panel.Y + 10), 18, Color.Yellow);
}

Draw.WorldRing(Player.Position, 150, 3, Color.Cyan);
```

`Draw.Panel` finds a place clear of the game's HUD and of the other mods' panels. For an image, put it in `assets/` and load it once in `OnLoad` with `Image.Load("assets/heart.png")`, then draw it with `Draw.Image`.

### Buttons and keys

```csharp
if (Input.Pad().WasPressed(PadButtons.Z))
{
    Player.Water = Player.MaxWater;
}

if (Input.WasPressed(Key.F4))
{
    Game.Warp(Area.BiancoHills, episode: 2);
}
```

Better than a fixed key is one the player may change: `Input.Bind("warp", Key.F4)` in `OnLoad`, kept in a field. `Events.PadRead` is where you change what the game itself reads.

### Settings

Made as fields of the mod or in `OnLoad`. They show in the Mods menu, and are remembered.

```csharp
Setting<bool> enabled = Settings.Toggle("enabled", "Enabled", true);
Setting<float> speed = Settings.Number("speed", "Speed", 1.5f, min: 1, max: 3);
Setting<Nozzle> nozzle = Settings.Choice("nozzle", "First nozzle", Nozzle.Hover);
speed.Changed += value => Log.Info($"The speed is {value} now");
if (enabled)
{
    Player.ForwardSpeed *= speed;
}
```

### The stage

```csharp
foreach (GameObject actor in Stage.ActorsNear(Player.Position, 1000, ActorStates.SmallEnemy))
{
    actor.Defeat();
}

Vector3? wall = Stage.Raycast(Player.Position, Player.Position + (Player.Forward * 500));
Ground? ground = Stage.GroundAt(Player.Position);
Stage.Splash(Player.Position, 30);
Stage.CleanGoop(Player.Position, 500);
```

### Files

`ModFiles.Own` keeps files for the mod, and `ModFiles.Current` for the save file being played: they are saved, copied and erased with it.

```csharp
ModFiles.Current.WriteText("best-time.txt", "81.4");
string? best = ModFiles.Current.ReadText("best-time.txt");
```

Data that comes with the mod is under `Mod.Folder`.

### And more

| | |
| --- | --- |
| `Game`, `World` | Progress, flags of the save file, HUD, episodes and their names, cutscenes |
| `Camera` | Where it is, and where a place of the world is on the screen. Change it in `Events.Camera` |
| `Sound` | The game's sounds, and your own WAV files with `SoundClip.Load` |
| `Water` | FLUDD's drops: make them, follow them, move them |
| `Mesh`, `Texture`, `Models` | Your own 3D models in the world |
| `HeldFludd`, `SplitScreen` | FLUDD in first person, two players on one screen |
| `Net` | Multiplayer games: commands of the host for the players' games |
| `CustomEvent`, `Services` | Talk to other mods |

A newer game, of mod API 1.9, has these too:

| | |
| --- | --- |
| `Levels` | The levels the player added: list them, enter one |
| `SolidBody` | Solid shapes that move: a lift, a raft. Draw a `Mesh` with it |
| `GameObject.Model`, `Player.Model` | A model part by part: colour it, hide it, take off a hat, find where a hand is |
| `Sound.PlayMusic` | Your own music, from a WAV file with `MusicClip.Load` |
| `Game.FluddSays`, `TalkEvent.Text` | Your own words for FLUDD, and for the characters |
| `Image.FromDisc`, `Game.SetHudPicture` | A picture of the player's disc, and your own on the HUD |

Your mod still loads in a game of API 1.8. There, they throw a `NotSupportedException`. To do without them, ask first:

```csharp
if (Game.ApiVersion >= new Version(1, 9))
{
    Game.FluddSays("Follow that road!");
}
```

**[The game's own objects](game-objects.md)** goes further: the classes of the game itself in C#, to change what a coin does or make an actor the game never had. **[Hooks](hooks.md)** put a method of yours in place of any of 12,400 functions of the game.

[samples/AirJump](../samples/AirJump/AirJumpMod.cs) is a whole mod in a hundred lines: a jump in the air on FLUDD's water, with settings, a key, a panel, a sound and a splash.

## When something goes wrong

- **The mod is not in the Mods menu.** The game looks for `mods/<id>/mod.ini` and `mods/<id>/bin/windows-x86_64/<id>.dll`. Its log says what it found.
- **"This mod needs mod API 1.8"** in the log: update the game in the launcher.
- **"this came later: update the game"** in the log: the mod uses something of API 1.9 in an older game.
- **The linker is not found** when you publish: install the C++ tools of Visual Studio, above.
- **"needs a mod that runs csharp scripts"** in the Mods menu: C# Scripts is missing or off.
- **Your code fails**: the log has the exception, under your mod's id.
