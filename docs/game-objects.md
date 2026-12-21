# The game's own objects

[Getting started](getting-started.md) shows the easy way, that does not break when the game is updated. `SunNet.Engine` is the other way: the classes of the game itself, 2,800 classes and enums with their fields and functions, in C#. You read them, call them, derive from them, and make actors the game never had.

**It may break with an update of the game.** What a mod needs is looked for by name in the player's own build. When a name is gone, the mod gets an `EngineException` that says which one, and the game goes on. Use `SunNet` where it does the job, and `SunNet.Engine` for the rest: they work together.

## Get it

Scripts have it already. A native mod adds the package, beside `SunNet`:

```
dotnet add package SunNet.Engine --prerelease
```

Then, at the top of the file:

```csharp
using System.Numerics;
using SunNet.Engine;
using SunNet.Engine.JDrama;
```

The names are those of the game's code, as the [port](https://github.com/chasem-dev/sms-pc-port) has it in its `decomp` folder: `TMario`, `mPosition`, `unk38` for a field nobody understands yet. Read the C++ there to know what a function does. `SunNet.Engine` has the same classes, and your editor completes them.

## Read and change an object

```csharp
if (Scene.Mario is { } mario)
{
    Log.Info($"{mario.ClassName} at {mario.mPosition}, {mario.mHealth} health");
    mario.mPosition += new Vector3(0, 300, 0);
    mario.mFaceAngle = mario.mFaceAngle with { Y = GameAngle.FromDegrees(90) };
}
```

`mario.Dump()` is every field with what is in it, a line each, for the log.

What you find is an object of some class. `As` asks the game whether it is of another too, and gives null when it is not:

```csharp
foreach (THitActor actor in Scene.Actors(SceneGroup.Enemies))
{
    if (actor.As<TSpineEnemy>() is { } enemy)
    {
        enemy.mPosition += new Vector3(0, 100, 0);
    }
}

TMapObjBase? sign = Scene.Find<TMapObjBase>("the name the level gives it");
TLiveActor? nearest = Stage.ActorsNear(Player.Position, 1000).FirstOrDefault().As<TLiveActor>();
```

`As` goes from a `GameObject` of `SunNet` to a class of the game, and `ToGameObject()` back.

What is outside of any class is in `Globals` (variables, `Globals.gpMap`) and `Functions` (`Functions.SMS_MakeMActor`). Those of the namespace `JDrama` are in `JDramaGlobals` and `JDramaFunctions`, and so on.

## Make an object of the game

```csharp
Vector3 place = Player.Position + (Player.Forward * 300) + new Vector3(0, 100, 0);
TMapObjBase mushroom = TMapObjBaseManager.newAndRegisterObj("mushroom1up", place, Vector3.Zero, Vector3.One);
mushroom.appear();

// Each stage has twenty coins to spare, for those that enemies leave. 0x2000000E is the type of a coin.
TMapObjBase? coin = Globals.gpItemManager.makeObjAppear(place.X + 200, place.Y, place.Z, 0x2000000E, false);
```

**A wrong call closes the game**, as it does in C++: `newAndRegisterObj` with a name the game does not know, for one. The game's log then names the function it was in, at its end.

## Change what an object does

Derive from its class and override its functions, as in C++. `base` is the game's own.

```csharp
/// <summary>A coin that runs away from Mario.</summary>
internal sealed class ShyCoin() : TCoin("shy coin")
{
    public override void perform(uint cue, TGraphics graphics)
    {
        Vector3 away = mPosition - Player.Position;
        if ((cue & 1) != 0 && away.Length() is > 1 and < 400)
        {
            mPosition += Vector3.Normalize(away with { Y = 0 }) * 6;
        }

        base.perform(cue, graphics);
    }
}
```

Make one with `new`. It is in the game's memory, and the game calls your function as it calls its own:

```csharp
var coin = new ShyCoin { mPosition = Player.Position + (Player.Forward * 500), mScaling = Vector3.One };
coin.initAndRegister("coin");

// It stays, as those of the levels do. Without it, and with appear(), it goes after a while, as those that enemies leave.
coin.unkF8 |= 0x10000000;
coin.makeObjAppeared();
```

**Every coin of the levels** may be yours: the levels name the class of each object, and you say what to make for that name. Do it in `OnLoad`, before a stage is loaded.

```csharp
SceneObjects.Register("Coin", static () => new ShyCoin());
```

The name may be new too, for levels that you make.

**An object that is there already** becomes yours with the other constructor:

```csharp
internal sealed class Taken(TCoin coin) : TCoin(coin)
{
    // Overrides, as above.
}
```

## Make an actor the game never had

Derive from `TLiveActor`, and give the actor to the stage:

```csharp
Scene.Add(new Buddy());
```

[samples/Buddy](../samples/Buddy/Buddy.cs) is one in eighty lines: a little FLUDD that flies beside Mario and sprays the enemies near him. It is a script: change it as you play.

The game calls `perform` several times a tick, and `cue` says what for. Several may come at once: test one with `(cue & 1) != 0`.

| Cue | For |
| --- | --- |
| `1` | Move |
| `2` | Pose the model |
| `4` | Place it before the camera |
| `8` | Draw what is not a model |
| `0x200` | Hand the model over to be drawn |

`initHitActor` makes it touch things:

```csharp
// Its type, how many it may touch at once, the kinds it touches, then the radius and height it touches with, and is touched with.
initHitActor(0x10000099, 5, unchecked((int)0x80000000), 150, 200, 150, 200);
```

It is told only of the kinds in the third number: `0x80000000` is Mario, `0x40000000` the objects, `0x10000000` the enemies, `0x08000000` the bosses. What it touches in a tick is in `mCollisions`, from 0 to `mColCount`. What hits it calls its `receiveMessage`.

## Rules

- **An object is good until the stage changes.** The game then takes all its memory back. Make yours again in each stage, and keep nothing past `Events.StageLoaded`.
- **The game has one thread.** An object used from another throws. See `GameThread.Post`.
- **A null is a null**: the editor may not warn you where the game gives one. An exception says so.
- **An exception in an override stays out of the game.** The log has it once, and the function gives 0 or nothing back.
- **What your mod put in the stage leaves with it**, when a script is saved again or the mod is switched off. What it wrote in the game's own objects stays.
- **`Destroy()` is for what you made** and took out with `Scene.Remove`. The stage does it for the rest.
- **Your class must be `internal` or `public`, and not generic.** The compiler says so otherwise.

## How the game's types look in C#

| In the game | In C# |
| --- | --- |
| `f32`, `u32`, `s16`... | `float`, `uint`, `short`... `BOOL` is an `int` in functions |
| `TVec3<f32>`, `Vec` | `Vector3` |
| `MtxPtr`, `Mtx` | `Matrix34`: it turns into a `Matrix4x4` and back by itself |
| An angle in 16 bits | `short`: `GameAngle` turns it into degrees and back |
| `const char*` | `CString`: write a C# text |
| `TFoo*` | `TFoo`, null for 0 |
| `TFoo**` | `PointersTo<TFoo>`, used as an array, for a field; `nint*` for a parameter |
| A list | The class, and `Items` on it: go through it, count it, and for those of the scene add and remove |
| A second base class | `AsTheBase`, as `mario.AsTActor` |

## What is not there

- **A function that the compiler wrote inside those that call it**: `getModel()` is nowhere in the game's build. Use the field it reads, `mModel`.
- **Overrides of a second base class**: only the functions of the first line of classes can be overridden.
- **An override is for the objects of your class only.** To change what a function does for all, or one that is not virtual, [hook it](hooks.md).
- **Windows x64 only**, as the launcher builds the game there.
