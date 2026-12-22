using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.ExceptionServices;
using SunNet.Native;

namespace SunNet.Hosting;

/// <summary>Runs a mod for the game. For the entry points SunNet.Generators writes: mods have no use for it.</summary>
public static unsafe class ModRuntime
{
    /// <summary>The version of the game's mod API the library is written for.</summary>
    public const uint ApiVersion = ((uint)SmsConstants.ModApiMajor << 16) | SmsConstants.ModApiMinor;

    /// <summary>The number of its beta, 0 for a release.</summary>
    public const uint ApiPrerelease = SmsConstants.ModApiPrerelease;

    /// <summary>The oldest game a mod loads in. What came after it is checked for when it is used: <see cref="NativeApi.Need"/>.</summary>
    internal const int OldestMinor = 8;

    private static Mod? _mod;
    private static bool _guarded;

    /// <summary>Loads the mod. Returns 0, or 1 when it refuses.</summary>
    /// <param name="mod">The game's SmsMod.</param>
    /// <param name="api">The game's SmsApi.</param>
    /// <param name="create">Makes the mod.</param>
    public static int Load(nint mod, nint api, Func<Mod> create)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(create);
            var table = (SmsApi*)api;
            NativeApi.Attach((SmsMod*)mod, table);
            if (table->Minor < OldestMinor)
            {
                Log.Error($"This mod needs mod API {SmsConstants.ModApiMajor}.{OldestMinor}, and the game has {table->Major}.{table->Minor}: update the game.");
                return 1;
            }

            GameThread.Enter();
            Events.Subscribe<FrameEvent>(static _ => GameThread.RunWaiting(), EventPriority.First);
            _mod = create();
            Startup.Run(_mod);
            _mod.OnLoad();
            return 0;
        }
        catch (Exception e)
        {
            Log.Error("The mod could not be loaded", e);
            _mod = null;
            RemoveHandlers();
            MenuOption.ForgetAll();
            Undo.Run();
            return 1;
        }
    }

    /// <summary>Unloads the mod.</summary>
    public static void Unload()
    {
        try
        {
            GameThread.Enter();
            _mod?.OnUnload();
        }
        catch (Exception e)
        {
            Log.Error("The mod failed as it was unloaded", e);
        }

        _mod = null;
        RemoveHandlers();
        MenuOption.ForgetAll();
        Undo.Run();
    }

    /// <summary>Loads a mod found in an assembly made while the game runs: a script.</summary>
    /// <param name="mod">The game's SmsMod.</param>
    /// <param name="api">The game's SmsApi.</param>
    /// <param name="type">The mod's class.</param>
    /// <returns>0, or 1 when it refuses.</returns>
    public static int Load(nint mod, nint api, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type) =>
        Load(mod, api, () => (Mod)type.GetConstructor(Type.EmptyTypes)!.Invoke(BindingFlags.DoNotWrapExceptions, null, null, null));

    /// <summary>Logs the exceptions no one catches on the mod's own threads and in tasks, instead of closing the game. Only for a runtime the mod has to itself.</summary>
    public static void GuardThreads()
    {
        // Once: the player may switch a mod off and on again, and its library stays loaded meanwhile.
        if (_guarded)
        {
            return;
        }

        _guarded = true;
        ExceptionHandling.SetUnhandledExceptionHandler(static e =>
        {
            Log.Error("A thread of the mod failed", e);
            return true;
        });

        // Told once the task is collected: a while after it failed.
        TaskScheduler.UnobservedTaskException += static (_, e) =>
        {
            Log.Error("A task nobody awaits failed", e.Exception.InnerExceptions is [{ } only] ? only : e.Exception);
            e.SetObserved();
        };
    }

    private static void RemoveHandlers()
    {
        try
        {
            Subscription.RemoveAll();
        }
        catch (Exception e)
        {
            Log.Error("The handlers of the mod could not be removed", e);
        }
    }
}
