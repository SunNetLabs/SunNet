using System.Reflection;
using System.Runtime.Loader;
using SunNet.Hosting;

namespace SunNet.Scripting;

/// <summary>A script as it was compiled once, with a SunNet of its own: what a mod keeps in static fields is not shared with another.</summary>
/// <remarks>It is never taken out of memory: the game may still hold the address of one of its functions.</remarks>
internal sealed class ScriptVersion
{
    private readonly Func<nint, nint, Type, int> _load;
    private readonly Action _unload;
    private readonly Type _mod;

    private ScriptVersion(Type mod, Type runtime)
    {
        _mod = mod;
        _load = runtime.GetMethod(nameof(ModRuntime.Load), [typeof(nint), typeof(nint), typeof(Type)])!.CreateDelegate<Func<nint, nint, Type, int>>();
        _unload = runtime.GetMethod(nameof(ModRuntime.Unload))!.CreateDelegate<Action>();
    }

    /// <summary>Makes a compiled script ready to be loaded. Runs none of its code.</summary>
    /// <param name="name">The script's id.</param>
    /// <param name="library">What the compiler made.</param>
    /// <exception cref="ScriptException">It has no mod, or several.</exception>
    public static ScriptVersion Open(string name, byte[] library)
    {
        var context = new AssemblyLoadContext(name);
        Assembly sunnet = context.LoadFromAssemblyPath(typeof(Mod).Assembly.Location);
        Type mod = sunnet.GetType(typeof(Mod).FullName!, true)!;
        Type[] found = [.. context.LoadFromStream(new MemoryStream(library)).GetTypes().Where(t => !t.IsAbstract && t.IsSubclassOf(mod))];
        return found switch
        {
            [] => throw new ScriptException("No class derives from Mod: there is nothing to run."),
            [{ } one] when one.GetConstructor(Type.EmptyTypes) is null => throw new ScriptException($"{one.Name} needs a public constructor without parameters."),
            [{ } one] => new ScriptVersion(one, sunnet.GetType(typeof(ModRuntime).FullName!, true)!),
            _ => throw new ScriptException($"A script is one mod, but {string.Join(", ", found.Select(t => t.Name))} derive from Mod."),
        };
    }

    /// <summary>Runs it. Returns whether it is loaded: if not, it said why in the log.</summary>
    /// <param name="script">The SmsMod of the script.</param>
    /// <param name="api">The game's SmsApi.</param>
    public bool Load(nint script, nint api) => _load(script, api, _mod) == 0;

    /// <summary>Stops it.</summary>
    public void Unload() => _unload();
}
