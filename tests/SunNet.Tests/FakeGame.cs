using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SunNet.Hosting;
using SunNet.Native;

namespace SunNet.Tests;

/// <summary>Stands for the game: takes the mod's handlers and its log, and sends it events.</summary>
internal static unsafe class FakeGame
{
    private static readonly SmsApi* Api = (SmsApi*)NativeMemory.AllocZeroed((nuint)sizeof(SmsApi));
    private static readonly SmsCoreApi* Core = (SmsCoreApi*)NativeMemory.AllocZeroed((nuint)sizeof(SmsCoreApi));

    public static List<string> Lines { get; } = [];

    public static List<(int Handle, uint Type, nint Function, nint User, int Priority)> Handlers { get; } = [];

    public static int Load(Mod mod, ushort minor = SmsConstants.ModApiMinor)
    {
        Lines.Clear();
        Handlers.Clear();
        Core->Log = &Log;
        Core->Subscribe = &Subscribe;
        Core->Unsubscribe = &Unsubscribe;
        Api->Major = 1;
        Api->Minor = minor;
        Api->Core = Core;
        return ModRuntime.Load(1, (nint)Api, () => mod);
    }

    /// <summary>Sends an event as the game does. Returns whether a handler refused it.</summary>
    public static bool Send(EventId id, void* data = null)
    {
        bool refused = false;
        var sent = new SmsEvent { Type = (uint)id, Data = data };
        foreach ((int _, uint _, nint function, nint user, int _) in Handlers.Where(h => h.Type == (uint)id).OrderBy(h => h.Priority).ToArray())
        {
            refused |= ((delegate* unmanaged[Cdecl]<SmsMod*, SmsEvent*, void*, int>)function)((SmsMod*)1, &sent, (void*)user) == SmsConstants.Cancel;
        }

        return refused;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Log(SmsMod* mod, int level, byte* text) => Lines.Add($"{(LogLevel)level}: {Marshal.PtrToStringUTF8((nint)text)}");

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Subscribe(SmsMod* mod, uint type, delegate* unmanaged[Cdecl]<SmsMod*, SmsEvent*, void*, int> handler, void* user, int priority)
    {
        int handle = Handlers.Count == 0 ? 1 : Handlers.Max(h => h.Handle) + 1;
        Handlers.Add((handle, type, (nint)handler, (nint)user, priority));
        return handle;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Unsubscribe(SmsMod* mod, int handle) => Handlers.RemoveAll(h => h.Handle == handle);
}
