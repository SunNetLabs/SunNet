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
    private static readonly SmsConfigApi* Config = (SmsConfigApi*)NativeMemory.AllocZeroed((nuint)sizeof(SmsConfigApi));
    private static readonly SmsNetApi* Net = (SmsNetApi*)NativeMemory.AllocZeroed((nuint)sizeof(SmsNetApi));
    private static readonly SmsFilesApi* Files = (SmsFilesApi*)NativeMemory.AllocZeroed((nuint)sizeof(SmsFilesApi));
    private static readonly SmsModelApi* Models = (SmsModelApi*)NativeMemory.AllocZeroed((nuint)sizeof(SmsModelApi));
    private static readonly SmsPartsApi* Parts = (SmsPartsApi*)NativeMemory.AllocZeroed((nuint)sizeof(SmsPartsApi));
    private static readonly SmsBodiesApi* Bodies = (SmsBodiesApi*)NativeMemory.AllocZeroed((nuint)sizeof(SmsBodiesApi));
    private static readonly List<string> EventNames = [];

    private static delegate* unmanaged[Cdecl]<SmsMod*, SmsMod*, void*, int> _startScript;
    private static delegate* unmanaged[Cdecl]<SmsMod*, SmsMod*, void*, void> _stopScript;

    public static List<string> Lines { get; } = [];

    public static List<(int Handle, uint Type, nint Function, nint User, int Priority)> Handlers { get; } = [];

    /// <summary>The settings' file.</summary>
    public static Dictionary<string, float> Values { get; } = [];

    /// <summary>The lines of the Mods menu, their texts read.</summary>
    public static List<(SmsOption Option, string Key, string Label, string[] Choices)> Options { get; } = [];

    /// <summary>The commands sent to players.</summary>
    public static List<(uint To, SmsCmd Command, string? Text)> Commands { get; } = [];

    /// <summary>The services, by name.</summary>
    public static Dictionary<string, (uint Version, nint Service)> Provided { get; } = [];

    /// <summary>The mod's files, by scope and name.</summary>
    public static Dictionary<(int Scope, string Name), byte[]> Kept { get; } = [];

    /// <summary>The folder of the script, the mod of handle 2.</summary>
    public static string ScriptFolder { get; set; } = "";

    /// <summary>Where the mods keep their data.</summary>
    public static string DataFolder { get; set; } = "";

    /// <summary>The place the last model was drawn at.</summary>
    public static float[] Place { get; } = new float[12];

    /// <summary>The bodies that are there.</summary>
    public static HashSet<uint> Solid { get; } = [];

    /// <summary>Loads a mod.</summary>
    /// <param name="mod">The mod.</param>
    /// <param name="minor">The version of the game's API: before 9 it has no table after the models'.</param>
    /// <param name="moved">The game has a table of its own after the models'.</param>
    public static int Load(Mod mod, ushort minor = SmsConstants.ModApiMinor, bool moved = false)
    {
        Lines.Clear();
        Handlers.Clear();
        Values.Clear();
        Options.Clear();
        Commands.Clear();
        Provided.Clear();
        Kept.Clear();
        Solid.Clear();
        Core->HostRuntime = &HostRuntime;
        Core->ModId = &ModId;
        Core->ModDir = &ModDir;
        Core->DataDir = &DataDir;
        Core->EventId = &GetEventId;
        Core->Emit = &Emit;
        Core->Provide = &Provide;
        Core->Require = &Require;
        Config->GetInt = &GetInt;
        Config->SetInt = &SetInt;
        Config->GetFloat = &GetFloat;
        Config->SetFloat = &SetFloat;
        Config->AddOption = &AddOption;
        Net->Send = &SendCommand;
        Files->Read = &ReadFile;
        Files->Write = &WriteFile;
        Files->Remove = &RemoveFile;
        Models->Create = &CreateModel;
        Models->Draw = &DrawModel;
        Models->Frame = &FrameOf;
        Models->Destroy = &DestroyModel;
        Core->Log = &Log;
        Core->Subscribe = &Subscribe;
        Core->Unsubscribe = &Unsubscribe;
        Parts->Size = (uint)sizeof(SmsPartsApi);
        Parts->Magic = SmsConstants.PartsMagic;
        Bodies->Size = (uint)sizeof(SmsBodiesApi);
        Bodies->Magic = SmsConstants.BodiesMagic;
        Bodies->Create = &CreateBody;
        Bodies->Place = &PlaceBody;
        Bodies->Destroy = &DestroyBody;
        Core->Size = (uint)(minor < 9 ? (byte*)&Core->SetModOn - (byte*)Core : sizeof(SmsCoreApi));
        Core->SetModOn = &SetModOn;
        Api->Size = (uint)(minor < 9 ? (byte*)&Api->Parts - (byte*)Api : sizeof(SmsApi));
        Api->Parts = moved ? null : Parts;
        Api->Levels = moved ? (SmsLevelsApi*)Parts : null;
        Api->Bodies = Bodies;
        Api->Major = 1;
        Api->Minor = minor;
        Api->Core = Core;
        Api->Config = Config;
        Api->Net = Net;
        Api->Files = Files;
        Api->Models = Models;
        return ModRuntime.Load(1, (nint)Api, () => mod);
    }

    /// <summary>Sends an event as the game does. Returns whether a handler refused it.</summary>
    public static bool Send(EventId id, void* data = null, uint size = 0)
    {
        bool refused = false;
        var sent = new SmsEvent { Type = (uint)id, Data = data, Size = size };
        foreach ((int _, uint _, nint function, nint user, int _) in Handlers.Where(h => h.Type == (uint)id).OrderBy(h => h.Priority).ToArray())
        {
            sent.Cancelled = refused ? 1 : 0;
            refused |= ((delegate* unmanaged[Cdecl]<SmsMod*, SmsEvent*, void*, int>)function)((SmsMod*)1, &sent, (void*)user) == SmsConstants.Cancel;
        }

        return refused;
    }

    /// <summary>Has the mod that runs scripts start one.</summary>
    public static int StartScript() => _startScript((SmsMod*)1, (SmsMod*)2, null);

    /// <summary>Has it stop the script.</summary>
    public static void StopScript() => _stopScript((SmsMod*)1, (SmsMod*)2, null);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int HostRuntime(SmsMod* host, byte* runtime, delegate* unmanaged[Cdecl]<SmsMod*, SmsMod*, void*, int> start, delegate* unmanaged[Cdecl]<SmsMod*, SmsMod*, void*, void> stop, void* user)
    {
        _startScript = start;
        _stopScript = stop;
        return 1;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte* ModId(SmsMod* mod) => (byte*)Marshal.StringToCoTaskMemUTF8("test-script");

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte* ModDir(SmsMod* mod) => (byte*)Marshal.StringToCoTaskMemUTF8(ScriptFolder);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte* DataDir(SmsMod* mod) => (byte*)Marshal.StringToCoTaskMemUTF8(DataFolder);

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

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint GetEventId(byte* name)
    {
        string text = Marshal.PtrToStringUTF8((nint)name)!;
        if (!EventNames.Contains(text))
        {
            EventNames.Add(text);
        }

        return 0x10000u + (uint)EventNames.IndexOf(text);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Emit(SmsMod* mod, uint type, void* data, uint size) => Send((EventId)type, data, size) ? 1 : 0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Provide(SmsMod* mod, byte* name, uint version, void* service)
    {
        Provided[Marshal.PtrToStringUTF8((nint)name)!] = (version, (nint)service);
        return 1;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void* Require(SmsMod* mod, byte* name, uint version) =>
        Provided.TryGetValue(Marshal.PtrToStringUTF8((nint)name)!, out (uint Version, nint Service) found) && found.Version >= version ? (void*)found.Service : null;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int GetInt(SmsMod* mod, byte* key, int value) => (int)Values.GetValueOrDefault(Marshal.PtrToStringUTF8((nint)key)!, value);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void SetInt(SmsMod* mod, byte* key, int value) => Values[Marshal.PtrToStringUTF8((nint)key)!] = value;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static float GetFloat(SmsMod* mod, byte* key, float value) => Values.GetValueOrDefault(Marshal.PtrToStringUTF8((nint)key)!, value);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void SetFloat(SmsMod* mod, byte* key, float value) => Values[Marshal.PtrToStringUTF8((nint)key)!] = value;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int AddOption(SmsMod* mod, SmsOption* option)
    {
        var choices = new string[option->ChoiceCount];
        for (int i = 0; i < choices.Length; i++)
        {
            choices[i] = Marshal.PtrToStringUTF8((nint)option->Choices[i])!;
        }

        Options.Add((*option, Marshal.PtrToStringUTF8((nint)option->Key)!, Marshal.PtrToStringUTF8((nint)option->Label)!, choices));
        return 1;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint SendCommand(uint to, SmsCmd* command)
    {
        Commands.Add((to, *command, Marshal.PtrToStringUTF8((nint)command->Text)));
        return to;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int ReadFile(SmsMod* mod, int scope, byte* name, void* buffer, uint room)
    {
        if (!Kept.TryGetValue((scope, Marshal.PtrToStringUTF8((nint)name)!), out byte[]? data))
        {
            return -1;
        }

        if (buffer is not null)
        {
            data.AsSpan(0, Math.Min(data.Length, (int)room)).CopyTo(new Span<byte>(buffer, (int)room));
        }

        return data.Length;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int WriteFile(SmsMod* mod, int scope, byte* name, void* data, uint size)
    {
        if (data is null)
        {
            return 0;
        }

        Kept[(scope, Marshal.PtrToStringUTF8((nint)name)!)] = new Span<byte>(data, (int)size).ToArray();
        return 1;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int RemoveFile(SmsMod* mod, int scope, byte* name) => Kept.Remove((scope, Marshal.PtrToStringUTF8((nint)name)!)) ? 1 : 0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint CreateModel(SmsMod* mod, Corner* corners, int count) => 7;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void DestroyModel(SmsMod* mod, uint mesh)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int DrawModel(uint mesh, int frame, int player, float* place)
    {
        new Span<float>(place, 12).CopyTo(Place);
        return 1;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int FrameOf(int frame, int player, float* place)
    {
        Place.CopyTo(new Span<float>(place, 12));
        return 1;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int SetModOn(SmsMod* mod, byte* id, int on) => Marshal.PtrToStringUTF8((nint)id) == "other" ? 1 : 0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint CreateBody(SmsMod* mod, System.Numerics.Vector3* corners, int triangles, uint ground)
    {
        uint body = Solid.Count == 0 ? 1 : Solid.Max() + 1;
        _ = Solid.Add(body);
        return body;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int PlaceBody(uint body, float* place) => Solid.Contains(body) ? 1 : 0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int DestroyBody(SmsMod* mod, uint body) => Solid.Remove(body) ? 1 : 0;
}
