# Hooks

A hook puts a method of your mod in place of a function of the game. You see what it is called with, change it, change what it returns, call the game's own when you want, or never. 12,400 functions of the game may be hooked.

[Getting started](getting-started.md) has the easy way: look for an event first, as `Events.PlayerDamage`. Then see whether a class of yours will do: [the game's own objects](game-objects.md). A hook is for the rest: a function the game runs for all its objects, or one that is in no class.

**It may break with an update of the game**, as all of `SunNet.Engine`. The mod then does not load, and the log says which function is gone.

## Hook a function

```csharp
using SunNet;
using SunNet.Engine;

public sealed class HardMode : Mod
{
    protected override void OnLoad()
    {
    }

    [Hook(typeof(TMario), nameof(TMario.decHP))]
    private void OnHurt(Action<TMario, int> original, TMario mario, int amount)
    {
        Log.Info($"Mario loses {amount}");
        original(mario, amount * 2);
    }
}
```

That is all: the hook is in place before `OnLoad`, and goes with the mod. In a script, it is there as soon as you save.

The attribute takes the class and the name of the function. The method takes, in this order:

1. **The game's own function**, as an `Action` or a `Func`. Leave it out when you never call it.
2. **The object** it is called on. A static function has none.
3. **What the function takes**, and it returns what the function returns.

You need not know them: write the method as you can, and the error gives the line to copy.

```
SUNNET006: OnHurt does not fit TMario.decHP: write void OnHurt(Action<TMario, int> original, TMario self, int a1)
```

When several functions have one name, what the method takes says which is meant.

The method is in the mod's class. It may be in another when it is `static`: that class must be `internal` or `public`.

## What to do in it

```csharp
// Before: call the original last. After: call it first.
[Hook(typeof(TMario), nameof(TMario.getCoin))]
private void OnCoin(Action<TMario> original, TMario mario)
{
    original(mario);
    mario.mHealth = 8;
}

// Change what it returns.
[Hook(typeof(TMario), nameof(TMario.getJumpSlideControl))]
private float OnSlide(Func<TMario, float> original, TMario mario) => original(mario) * 3;

// In its place: Mario never squats.
[Hook(typeof(TMario), nameof(TMario.canSquat))]
private bool OnSquat(TMario mario) => false;
```

[samples/TimeStop](../samples/TimeStop/main.cs) stops time for all but Mario, with two hooks.

| Hook | Write |
| --- | --- |
| A virtual function | The class that has it: `typeof(TLiveActor), nameof(TLiveActor.perform)` is called for each class that has none of its own, or that calls it as its base |
| A constructor | `typeof(TCoin), ".ctor"`: call the original first, there is no object before |
| A function outside of classes | `typeof(Functions), nameof(Functions.SMS_MakeMActor)` |

A function with a pointer or a `ref` needs a delegate of your own, as `Action` cannot take one. The error writes it for you.

## Several hooks on one function

Each calls the next by its `original`: **the mod loaded last is called first**, and the game's own function comes at the end. If one does not call its original, those after it do not run.

A script that is saved again keeps its turn.

## When it goes wrong

- **An exception stays out of the game.** The log has it once for each kind, and the game gets what its own function gives. The function is not run twice if you had called it.
- **Another thread of the game** may call the function too, the one that loads or that plays music. Your method does not run there: the log says it once.
- **A hook that calls the function it hooks calls itself.** Call `original` instead.

## What a hook cannot do

- **Reach a copy.** To be faster, the game's compiler wrote small functions again inside of those that call them. A hook does not run there. The build warns you, and names those that have a copy: hook these instead.

  ```
  SUNNET008: The game's compiler put copies of TMario.ascend inside of functions that call it, and the hook does not run there. There are 2: TMario.descend, TMario.hangJumping.
  ```

  When it does not matter to your mod, write `#pragma warning disable SUNNET008` at the top of the file.
- **Tell functions that are one.** When two functions have the very same code, the game may keep one for both. The build warns you of that too (`SUNNET009`).
- **Change the middle of a function.** A hook is before, after, or in place of the whole. Take what it calls, or write it again in C#.
- **Change a field behind its caller's back, always.** The compiler knows what each function leaves alone, and the caller may go on with the value it had read before. If a change seems not to be seen, make it in a hook of the caller.
- **Hook what the build does not have**: a function that is only there as copies (`SUNNET005`).

## By hand

`NativeHook` takes addresses, and may be switched as the mod runs. It is for a function that the classes do not have, or that you choose late. The method is as C# writes one for native code, and must let no exception out.

```csharp
private static NativeHook? _hook;

private static unsafe void Install()
{
    nint function = GameProgram.Current.FindSymbol("_ZN6TMario5decHPEi");
    _hook = NativeHook.Install(function, (nint)(delegate* unmanaged<nint, int, void>)&OnHurt, parameters: 2, HookResult.None);
}

[UnmanagedCallersOnly]
private static unsafe void OnHurt(nint mario, int amount) =>
    ((delegate* unmanaged<nint, int, void>)_hook!.Original)(mario, amount * 2);
```

`_hook.IsOn = false` lets the game's own through, and `Remove()` takes the hook off. It also goes with the mod.
