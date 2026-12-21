using System.Runtime.InteropServices;
using SunNet.Hosting;

namespace SunNet.Scripting;

/// <summary>What src/SunNet.Host calls.</summary>
public static class Entry
{
    /// <summary>Starts the host of the scripts. Returns 0, or 1 when it refuses.</summary>
    /// <param name="mod">Its SmsMod.</param>
    /// <param name="api">The game's SmsApi.</param>
    [UnmanagedCallersOnly]
    public static int Load(nint mod, nint api)
    {
        ModRuntime.GuardThreads();
        return ModRuntime.Load(mod, api, static () => new ScriptingMod());
    }

    /// <summary>Stops it.</summary>
    [UnmanagedCallersOnly]
    public static void Unload() => ModRuntime.Unload();
}
