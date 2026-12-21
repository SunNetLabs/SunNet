using System.ComponentModel;
using SunNet.Native;

namespace SunNet.Engine;

/// <summary>A method of the mod's with <see cref="GameCubeHookAttribute"/>, for the code that SunNet.Generators writes: mods have no use for it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class GameCubePoint
{
    private readonly GameCubePatch _patch;
    private readonly string _method;

    private GameCubePoint(GameCubePatch patch, string method) => (_patch, _method) = (patch, method);

    /// <summary>Has the game call it.</summary>
    /// <param name="address">Where.</param>
    /// <param name="method">The method, for the log.</param>
    /// <param name="function">What the game is to call.</param>
    public static GameCubePoint Install(uint address, string method, nint function) => new(GameCubePatch.Call(address, function), method);

    /// <summary>The game calls the method, on any of its threads: there is nothing else to run there.</summary>
    public static void Enter()
    {
        if (NativeApi.IsGameThread)
        {
            GameThread.Enter();
        }
    }

    /// <summary>The method threw: the game's own code is back.</summary>
    /// <param name="exception">What it threw.</param>
    public void Fail(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        if (!NativeApi.IsGameThread)
        {
            GameThread.Post(() => Fail(exception));
        }
        else if (_patch.IsOn)
        {
            _patch.IsOn = false;
            Log.Error($"{_method} failed at 0x{_patch.Address:X8}, and the game goes on with its own code there", exception);
        }
    }
}
