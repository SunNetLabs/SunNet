using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace SunNet.Host;

/// <summary>The .NET of the mod's folder, started in this process through its hostfxr.</summary>
internal sealed unsafe class DotNetRuntime
{
    private const int LoadAssemblyAndGetFunctionPointer = 5;
    private const nint UnmanagedCallersOnlyMethod = -1;

    private readonly string _library;
    private readonly delegate* unmanaged<void*, void*, void*, nint, void*, nint*, int> _getFunction;

    /// <summary>Starts it, unless it already runs.</summary>
    /// <param name="root">The folder of dotnet: host/ and shared/.</param>
    /// <param name="library">The library to run, without its extension: its .runtimeconfig.json is beside it.</param>
    /// <exception cref="InvalidOperationException">It does not start.</exception>
    public DotNetRuntime(string root, string library)
    {
        _library = library + ".dll";
        string name = OperatingSystem.IsWindows() ? "hostfxr.dll" : OperatingSystem.IsMacOS() ? "libhostfxr.dylib" : "libhostfxr.so";
        string path = Directory.EnumerateFiles(Path.Combine(root, "host", "fxr"), name, SearchOption.AllDirectories).Single();
        nint hostfxr = NativeLibrary.Load(path);
        var initialize = (delegate* unmanaged<void*, InitializeParameters*, nint*, int>)NativeLibrary.GetExport(hostfxr, "hostfxr_initialize_for_runtime_config");
        var getDelegate = (delegate* unmanaged<nint, int, nint*, int>)NativeLibrary.GetExport(hostfxr, "hostfxr_get_runtime_delegate");
        var close = (delegate* unmanaged<nint, int>)NativeLibrary.GetExport(hostfxr, "hostfxr_close");

        void* config = Text(library + ".runtimeconfig.json"), rootText = Text(root);
        var parameters = new InitializeParameters { Size = (nuint)sizeof(InitializeParameters), HostPath = null, DotNetRoot = rootText };
        nint context, function;
        int result = initialize(config, &parameters, &context);
        Free(config);
        Free(rootText);

        // 1 and 2: another mod has started .NET before.
        if (result is < 0 or > 2)
        {
            throw new InvalidOperationException($"hostfxr_initialize_for_runtime_config: 0x{result:X8}");
        }

        result = getDelegate(context, LoadAssemblyAndGetFunctionPointer, &function);
        _ = close(context);
        if (result != 0)
        {
            throw new InvalidOperationException($"hostfxr_get_runtime_delegate: 0x{result:X8}");
        }

        _getFunction = (delegate* unmanaged<void*, void*, void*, nint, void*, nint*, int>)function;
    }

    /// <summary>The address of a static method marked UnmanagedCallersOnly.</summary>
    /// <param name="type">Its type, with its assembly.</param>
    /// <param name="method">Its name.</param>
    /// <exception cref="InvalidOperationException">It cannot be found.</exception>
    public nint GetFunction(string type, string method)
    {
        void* library = Text(_library), typeText = Text(type), methodText = Text(method);
        nint function;
        int result = _getFunction(library, typeText, methodText, UnmanagedCallersOnlyMethod, null, &function);
        Free(library);
        Free(typeText);
        Free(methodText);
        return result == 0 ? function : throw new InvalidOperationException($"{type}.{method}: 0x{result:X8}");
    }

    /// <summary>A text as hostfxr takes it: UTF-16 on Windows, UTF-8 elsewhere.</summary>
    private static void* Text(string text) =>
        OperatingSystem.IsWindows() ? Utf16StringMarshaller.ConvertToUnmanaged(text) : Utf8StringMarshaller.ConvertToUnmanaged(text);

    private static void Free(void* text) => Marshal.FreeCoTaskMem((nint)text);
}
