using System.ComponentModel;
using SunNet.Hosting;
using SunNet.Native;

namespace SunNet.Engine;

/// <summary>A hook of the mod's, for the code that SunNet.Generators writes: mods have no use for it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class HookPoint
{
    private readonly NativeHook _hook;
    private readonly string _method;
    private readonly HashSet<Type> _told = [];
    private bool _isToldOfThread;

    private HookPoint(NativeHook hook, string method)
    {
        _hook = hook;
        _method = method;
    }

    /// <summary>What to call for the game's own function.</summary>
    public nint Original => _hook.Original;

    /// <summary>How many times the mod has called it.</summary>
    public int Calls { get; private set; }

    /// <summary>Has the hooks of the mod installed as it is loaded.</summary>
    /// <param name="install">Installs them.</param>
    public static void Note(Action<Mod> install) => Startup.Note(install);

    /// <summary>Hooks a function.</summary>
    /// <param name="symbol">Its name for the linker.</param>
    /// <param name="name">Its name, for the log.</param>
    /// <param name="method">The mod's method.</param>
    /// <param name="replacement">What the game is to call.</param>
    /// <param name="parameters">How many parameters it has.</param>
    /// <param name="result">What it returns.</param>
    /// <exception cref="EngineException">The game does not have it, or it cannot be hooked.</exception>
    public static HookPoint Install(string symbol, string name, string method, nint replacement, int parameters, HookResult result)
    {
        nint function = GameProgram.Current.FindSymbol(symbol);
        return function == 0 ? throw new EngineException($"{name} is not in this build of the game: the hook {method} needs an update.")
            : new HookPoint(NativeHook.Install(function, GameProgram.Current.FindEnd(function), replacement, parameters, result, name), method);
    }

    /// <summary>The game calls the mod's method from now on.</summary>
    public void Start() => _hook.IsOn = true;

    /// <summary>The game calls the function. False when the mod's method is not to run: it is gone, or this is another thread than the game's.</summary>
    public bool Enter()
    {
        if (!NativeApi.IsGameThread)
        {
            if (!_isToldOfThread)
            {
                _isToldOfThread = true;
                Log.Warn($"The game also calls what {_method} hooks on another of its threads: the hook does not run there.");
            }

            return false;
        }

        GameThread.Enter();
        return _hook.IsOn;
    }

    /// <summary>The mod calls the game's own function.</summary>
    public void Count() => Calls++;

    /// <summary>The mod's method threw. Told once for each kind of exception: the game may call it many times a tick.</summary>
    /// <param name="exception">What it threw.</param>
    public void Fail(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        if (_told.Add(exception.GetType()))
        {
            Log.Error($"The hook {_method} failed, and the game goes on with its own function. It is not told again if it does", exception);
        }
    }
}
