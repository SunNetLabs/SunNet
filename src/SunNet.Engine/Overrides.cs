using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace SunNet.Engine;

/// <summary>What the classes of the mod override. SunNet.Generators notes it in a native mod, where nothing can be asked of a class.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class Overrides
{
    private static readonly Dictionary<Type, HashSet<string>> Known = [];

    /// <summary>Notes the functions a class overrides, those of the classes between it and the game's too.</summary>
    /// <param name="type">The class.</param>
    /// <param name="functions">Their names.</param>
    public static void Note(Type type, params string[] functions) => Known[type] = [.. functions];

    internal static HashSet<string> Of(Type type)
    {
        if (!Known.TryGetValue(type, out HashSet<string>? functions))
        {
            functions = RuntimeFeature.IsDynamicCodeSupported ? Find(type)
                : throw new InvalidOperationException($"What {type.Name} overrides is not known: the project needs the generator of the SunNet package.");
            Known[type] = functions;
        }

        return functions;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Only in a runtime that has every method.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Only in a runtime that has every method.")]
    private static HashSet<string> Find(Type type)
    {
        var functions = new HashSet<string>(StringComparer.Ordinal);
        for (Type? at = type; at is not null && at.Assembly != typeof(Overrides).Assembly; at = at.BaseType)
        {
            functions.UnionWith(at.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(m => m.IsVirtual && m.GetBaseDefinition().DeclaringType?.Assembly == typeof(Overrides).Assembly).Select(m => m.Name));
        }

        return functions;
    }
}
