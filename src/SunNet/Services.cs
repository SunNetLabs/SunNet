using System.Runtime.InteropServices;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>What mods give each other under a name, whatever language they are written in: a struct of function pointers, most often.</summary>
/// <remarks>Each mod in C# has its own runtime: only unmanaged types go from one to another. A mod that needs another lists it under "after" in its mod.ini.</remarks>
public static unsafe class Services
{
    /// <summary>Gives a service to the other mods.</summary>
    /// <param name="name">Its name: "author.mod.service".</param>
    /// <param name="version">Its version: add fields at its end only, and raise it.</param>
    /// <param name="service">The service.</param>
    /// <typeparam name="T">What it is.</typeparam>
    public static bool Provide<T>(string name, uint version, T service)
        where T : unmanaged
    {
        // Never freed: another mod may use it as long as the game runs.
        var kept = (T*)NativeMemory.Alloc((nuint)sizeof(T));
        *kept = service;
        fixed (byte* text = NativeText.Bytes(name))
        {
            return Table->Core->Provide(Self, text, version, kept) != 0;
        }
    }

    /// <summary>The service of another mod, or null when no mod gives it.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="minVersion">The least version needed.</param>
    /// <typeparam name="T">What it is, as its mod says.</typeparam>
    public static T? Require<T>(string name, uint minVersion)
        where T : unmanaged
    {
        fixed (byte* text = NativeText.Bytes(name))
        {
            var service = (T*)Table->Core->Require(Self, text, minVersion);
            return service is null ? null : *service;
        }
    }
}
