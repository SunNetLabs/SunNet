using System.Numerics;
using System.Runtime.InteropServices;
using SunNet.Engine;
using SunNet.Engine.JDrama;
using SunNet.SmokeMod;

// The game has copies of some, in functions that these checks do not go through.
#pragma warning disable SUNNET008

namespace SunNet.SmokeEngine;

/// <summary>Functions of the game that run the mod's: each kind of parameter and result, called by the game and by the mod.</summary>
internal static class Hooks
{
    private static bool _isOn;
    private static bool _isTurned;
    private static uint _lastCue;
    private static NativeHook? _native;

    /// <summary>How often the game called Mario's perform.</summary>
    public static int Performs { get; private set; }

    /// <summary>How often it called a function whose hook throws.</summary>
    public static int Throws { get; private set; }

    /// <summary>The coins that were made.</summary>
    public static int Coins { get; private set; }

    /// <summary>The jumps begun, told by the game itself.</summary>
    public static int Jumps { get; private set; }

    public static unsafe void Check()
    {
        TMario mario = Scene.Mario!;
        Checks.True(Performs > 2000 && _lastCue != 0, "the game calls the hook of a virtual function");
        Checks.True(Coins > 0, "and that of a constructor");
        Checks.True(Throws > 0, "and one that throws");

        mario.mHealth = 8;
        mario.decHP(1);
        Checks.Equal("a hook that lets it through", mario.mHealth, (short)7);
        float slide = mario.getJumpSlideControl(), pump = mario.getPumpFrame(), accelerate = mario.getJumpAccelControl();
        ushort key = TNameRef.calcKeyCode("abc");
        THitActor some = Scene.Actors(SceneGroup.Items).First();
        TLiveActor coin = some.As<TLiveActor>()!;
        Vector3 focus = coin.getFocalPoint();
        bool isUnder = mario.isUnderWater();

        _isOn = true;
        mario.mHealth = 8;
        mario.decHP(1);
        Checks.Equal("a parameter changed", mario.mHealth, (short)5);
        mario.mHealth = 8;
        Checks.Near("a float changed", mario.getJumpSlideControl(), slide + 2);
        Checks.Near("one that throws before", mario.getPumpFrame(), pump);
        Checks.Near("one that throws after", mario.getJumpAccelControl(), accelerate);
        Checks.Equal("a text, and a static function", TNameRef.calcKeyCode("abc"), (ushort)(key + 1));
        Checks.Equal("a text that the mod changed", TNameRef.calcKeyCode("other"), (ushort)(key + 1));
        Checks.Equal("a place", coin.getFocalPoint(), focus + new Vector3(0, 1, 0));
        _isTurned = true;
        Checks.Equal("a bool", mario.isUnderWater(), !isUnder);

        // The game asks it that to know if it is health or air that goes.
        mario.decHP(1);
        Checks.Equal("a hook that the game itself calls", mario.mHealth, (short)8);
        _isTurned = false;
        _isOn = false;

        nint function = GameProgram.Current.FindSymbol("_ZNK6TMario19getJumpSlideControlEv");
        _native = NativeHook.Install(function, (nint)(delegate* unmanaged<nint, float>)&Slide, 1, HookResult.Float);
        Checks.Near("a hook before a hook", mario.getJumpSlideControl(), slide * 3);
        _isOn = true;
        Checks.Near("both do their work", mario.getJumpSlideControl(), (slide + 2) * 3);
        _native.IsOn = false;
        Checks.Near("the first alone", mario.getJumpSlideControl(), slide + 2);
        _native.Remove();
        Checks.Throws<InvalidOperationException>("switched on once it is gone", () => _native.IsOn = true);
        _isOn = false;
        Checks.Near("none", mario.getJumpSlideControl(), slide);
        Checks.Throws<EngineException>("a function that cannot be hooked", () => NativeHook.Install(GameProgram.Current.FindSymbol("_Z14J3DPSMtx33CopyPA3_fS0_"), 1, 2, HookResult.None));
        Checks.Done("hooks");
    }

    [Hook(typeof(TMario), nameof(TMario.perform))]
    internal static void OnPerform(Action<TMario, uint, TGraphics> original, TMario mario, uint cue, TGraphics graphics)
    {
        Performs++;
        _lastCue |= cue;
        original(mario, cue, graphics);
    }

    [Hook(typeof(TMario), nameof(TMario.decHP))]
    internal static void OnHurt(Action<TMario, int> original, TMario mario, int amount) => original(mario, _isOn ? amount * 3 : amount);

    [Hook(typeof(TMario), nameof(TMario.getJumpSlideControl))]
    internal static float OnSlide(Func<TMario, float> original, TMario mario) => original(mario) + (_isOn ? 2 : 0);

    [Hook(typeof(TMario), nameof(TMario.getPumpFrame))]
    internal static float OnPump(TMario mario) => throw new InvalidOperationException("thrown on purpose before the original");

    [Hook(typeof(TMario), nameof(TMario.getJumpAccelControl))]
    internal static float OnAccelerate(Func<TMario, float> original, TMario mario)
    {
        _ = original(mario);
        Throws++;
        throw new InvalidOperationException("thrown on purpose after the original");
    }

    [Hook(typeof(TMario), nameof(TMario.isUnderWater))]
    internal static bool OnUnderWater(Func<TMario, bool> original, TMario mario) => original(mario) != _isTurned;

    [Hook(typeof(TNameRef), nameof(TNameRef.calcKeyCode))]
    internal static ushort OnKey(Func<CString, ushort> original, CString name) => _isOn ? (ushort)(original("abc") + 1) : original(name);

    [Hook(typeof(TLiveActor), nameof(TLiveActor.getFocalPoint))]
    internal static Vector3 OnFocus(Func<TLiveActor, Vector3> original, TLiveActor actor) => original(actor) + (_isOn ? Vector3.UnitY : Vector3.Zero);

    [Hook(typeof(TCoin), ".ctor")]
    internal static void OnCoin(Action<TCoin, CString> original, TCoin coin, CString name)
    {
        original(coin, name);
        Coins++;
    }

    [Hook(typeof(TMario), nameof(TMario.setStatusToJumping))]
    internal static uint OnJump(Func<TMario, uint, uint, uint> original, TMario mario, uint status, uint argument)
    {
        Jumps++;
        return original(mario, status, argument);
    }

    [UnmanagedCallersOnly]
    private static unsafe float Slide(nint mario) => ((delegate* unmanaged<nint, float>)_native!.Original)(mario) * 3;
}
