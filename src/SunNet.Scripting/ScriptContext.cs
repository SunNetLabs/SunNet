using System.Reflection;
using System.Runtime.Loader;
using SunNet.Engine;

namespace SunNet.Scripting;

/// <summary>What a version of a script runs in, with a SunNet and a SunNet.Engine of its own, loaded as it first uses them.</summary>
internal sealed class ScriptContext(string name) : AssemblyLoadContext(name)
{
    private static readonly Assembly[] Own = [typeof(Mod).Assembly, typeof(GameClass).Assembly];

    /// <inheritdoc/>
    protected override Assembly? Load(AssemblyName assemblyName) =>
        Array.Find(Own, a => a.GetName().Name == assemblyName.Name) is { } own ? LoadFromAssemblyPath(own.Location) : null;
}
