using System.Collections.Concurrent;

namespace SunNet.Engine.Symbols;

/// <summary>Everything the game's debug information says of its types and functions.</summary>
internal sealed class ProgramModel
{
    public ConcurrentDictionary<string, ClassModel> Classes { get; } = new(StringComparer.Ordinal);

    public ConcurrentDictionary<string, EnumModel> Enums { get; } = new(StringComparer.Ordinal);

    /// <summary>The functions outside of classes, by the linker's name.</summary>
    public ConcurrentDictionary<string, MethodModel> Functions { get; } = new(StringComparer.Ordinal);

    /// <summary>The global variables, by the linker's name.</summary>
    public ConcurrentDictionary<string, GlobalModel> Globals { get; } = new(StringComparer.Ordinal);
}
