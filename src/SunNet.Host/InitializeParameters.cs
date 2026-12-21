using System.Runtime.InteropServices;

namespace SunNet.Host;

/// <summary>hostfxr_initialize_parameters.</summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct InitializeParameters
{
    public nuint Size;
    public void* HostPath;
    public void* DotNetRoot;
}
