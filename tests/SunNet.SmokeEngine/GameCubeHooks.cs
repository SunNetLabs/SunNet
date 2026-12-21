using System.Numerics;
using System.Runtime.InteropServices;
using SunNet.Engine;
using SunNet.SmokeMod;

namespace SunNet.SmokeEngine;

/// <summary>Places in the middle of the game's functions, that mods for the GameCube change.</summary>
internal static class GameCubeHooks
{
    private const uint Jump = 0x02000880;

    private static GameCubePatch? _call;
    private static GameCubePatch? _word;
    private static bool _isThrowing;
    private static int _ran;

    /// <summary>Puts them in place, a while before <see cref="Check"/>.</summary>
    public static void Start() => _word = GameCubePatch.Word(0x80252124, 0x540004A5);

    public static unsafe void Check()
    {
        TMario mario = Scene.Mario!;
        Checks.True(_word!.IsReached, "the game asks for the word at an address");
        _word.Remove();
        Checks.Throws<InvalidOperationException>("switched on once it is gone", () => _word.IsOn = true);

        Vector3 speed = mario.mVel;
        float forward = mario.mForwardVel;
        mario.mForwardVel = 0;
        Checks.Near("a jump of the game's", JumpOf(mario), 42);
        _call = GameCubePatch.Call(0x80254534, (nint)(delegate* unmanaged<void>)&OnSpeed);
        Checks.Near("a jump of the mod's", JumpOf(mario), 12);
        Checks.True(_call.IsReached, "the game asks for the call at an address");
        _call.IsOn = false;
        Checks.Near("switched off", JumpOf(mario), 42);
        _call.IsOn = true;
        Checks.Near("and on again", JumpOf(mario), 12);
        _call.Remove();
        Checks.Near("taken off", JumpOf(mario), 42);
        (mario.mVel, mario.mForwardVel) = (speed, forward);

        _ = mario.changePlayerJumping(Jump, 0);
        Checks.Equal("a method with the attribute", _ran, 1);
        _isThrowing = true;
        _ = mario.changePlayerJumping(Jump, 0);
        _ = mario.changePlayerJumping(Jump, 0);
        Checks.Equal("one that throws is not called again", _ran, 2);
        Checks.Done("places");
    }

    // It is asked at each jump, also at those of the player.
    [GameCubeHook(0x80253A8C)]
    internal static bool OnSlip(TMario mario)
    {
        if (_call is null)
        {
            return mario.isForceSlip();
        }

        _ran++;
        return _isThrowing ? throw new InvalidOperationException("thrown on purpose at a place of the game") : mario.isForceSlip();
    }

    private static float JumpOf(TMario mario)
    {
        _ = mario.setStatusToJumping(Jump, 0);
        return mario.mVel.Y;
    }

    [UnmanagedCallersOnly]
    private static void OnSpeed()
    {
        TMario mario = HookValues.At<TMario>(GameCubePatch.Register(30));
        mario.mVel = mario.mVel with { Y = 12 };
    }
}
