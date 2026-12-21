using System.Text;
using System.Text.RegularExpressions;
using SunNet.Engine.Symbols;

namespace SunNet.EngineBindings;

/// <summary>Writes what the generator of hooks has to know of the functions: C# itself says nothing of how a value is given.</summary>
internal sealed partial class HookTable(Catalog catalog, TypeMap types, FunctionWriter functions, IReadOnlyDictionary<string, string[]> copies, ILookup<uint, string> addresses, IReadOnlyDictionary<string, uint> symbols)
{
    private readonly EntryList _ways = new();

    public int Functions { get; private set; }

    public int Copied { get; private set; }

    /// <summary>The attribute of the library.</summary>
    public string Types => $"[assembly: global::SunNet.Engine.GameTypes({_ways})]";

    /// <summary>The attribute of a class, or nothing when it has no function to hook.</summary>
    public string Write(ClassModel model, string indent)
    {
        string own = Names.Split(model.Name)[^1].Split('<')[0];
        return Write(model.Methods.Select(m => m.Name == own ? m with { Name = ".ctor", Returns = "void", IsStatic = false } : m), indent);
    }

    public string Write(IEnumerable<MethodModel> methods, string indent)
    {
        var list = new EntryList();
        var written = new HashSet<string>(StringComparer.Ordinal);
        foreach (MethodModel method in methods.Where(m => (m.Name == ".ctor" || Names.IsIdentifier(m.Name)) && catalog.HasSymbol(m.Symbol)).OrderBy(m => m.Name, StringComparer.Ordinal))
        {
            // What returns a reference to change gives its place: C# has none for a value of its own.
            if (types.Return(method.Returns) is not { } result || result.Type.StartsWith("ref ", StringComparison.Ordinal) || functions.Pass(method) is not { } parameters || !written.Add(method.Symbol))
            {
                continue;
            }

            string[] callers = copies.GetValueOrDefault(method.Symbol) ?? [];
            string shared = string.Join(", ", addresses[Address(method.Symbol)].Where(s => Same(s) != Same(method.Symbol)).Select(catalog.NameOf).Distinct().Where(n => n != catalog.NameOf(method.Symbol)));
            Functions++;
            Copied += callers.Length > 0 ? 1 : 0;
            _ = list.Add(string.Join('\t', method.Name, method.Symbol, method.IsStatic ? "s" : "", Way(result), string.Join(',', parameters.Select(p => Way(p.Way))), shared,
                callers.Length == 0 ? "" : $"{callers.Length}: {string.Join(", ", callers.Select(catalog.NameOf).Order(StringComparer.Ordinal).Take(3))}"));
        }

        return list.IsEmpty ? "" : $"{indent}[global::SunNet.Engine.GameFunctions({list})]\n";
    }

    /// <summary>The two names of a constructor for a whole object and for a part of one are the same to a mod.</summary>
    private static string Same(string symbol) => Whole().Replace(symbol, "$1E");

    [GeneratedRegex(@"([CD])[0-4]E")]
    private static partial Regex Whole();

    [GeneratedRegex(@"(?<![\w.:])(Vector[234]|Quaternion)\b")]
    private static partial Regex Numeric();

    [GeneratedRegex(@"(?<![\w.:])(Matrix34|GXColorS10|GXColor|ShortVector3|CString)\b")]
    private static partial Regex Own();

    [GeneratedRegex(@"(?<![\w.:$])(At<|To\(|Copy<|Keep\()")]
    private static partial Regex Helper();

    private uint Address(string symbol) =>
        symbols.TryGetValue(symbol, out uint address) || symbols.TryGetValue(symbol.Replace("C4E", "C1E", StringComparison.Ordinal), out address)
            || symbols.TryGetValue(symbol.Replace("C4E", "C2E", StringComparison.Ordinal), out address) ? address : 0;

    private int Way(Passing way) => _ways.Add(string.Join('\t', Full(way.Type), way.Native, Full(way.ToNative), Full(way.ToManaged), Full(way.Before), way.Modifier, way.IsHidden ? "h" : ""));

    /// <summary>The same in the code of a mod, that has neither the namespaces nor what is internal here.</summary>
    private static string Full(string text)
    {
        text = text.Replace("byte* $_ = stackalloc byte[$.Layout.Size]; $.CopyTo($_);", "byte* $_ = stackalloc byte[global::SunNet.Engine.HookValues.SizeOf($)]; global::SunNet.Engine.HookValues.Write($, (nint)$_);", StringComparison.Ordinal)
            .Replace("$.Check()", "global::SunNet.Engine.HookValues.To($)", StringComparison.Ordinal);
        text = Numeric().Replace(text, "global::System.Numerics.$1");
        text = Own().Replace(text, "global::SunNet.Engine.$1");
        return Helper().Replace(text, "global::SunNet.Engine.HookValues.$1");
    }
}
