using System.Text.RegularExpressions;
using SunNet.Engine.Symbols;

namespace SunNet.EngineBindings;

/// <summary>What is written of the game, and under which names.</summary>
internal sealed partial class Catalog
{
    /// <summary>What C# has a value for, that is copied: the others are objects used where they are.</summary>
    private static readonly Dictionary<string, string> Values = new(StringComparer.Ordinal)
    {
        ["Vec"] = "Vector3",
        ["JGeometry::TVec3<float>"] = "Vector3",
        ["JGeometry::TVec2<float>"] = "Vector2",
        ["S16Vec"] = "ShortVector3",
        ["JGeometry::TVec3<short int>"] = "ShortVector3",
        ["_GXColor"] = "GXColor",
        ["J3DGXColor"] = "GXColor",
        ["JUtility::TColor"] = "GXColor",
        ["_GXColorS10"] = "GXColorS10",
        ["J3DGXColorS10"] = "GXColorS10",
        ["Quaternion"] = "Quaternion",
    };

    private readonly ProgramModel _program;
    private readonly HashSet<string> _symbols;
    private readonly Lazy<Dictionary<string, string>> _functions;
    private readonly Dictionary<string, string> _types = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> _trivial = new(StringComparer.Ordinal);

    public Catalog(ProgramModel program, IEnumerable<string> symbols)
    {
        _program = program;
        _symbols = symbols.ToHashSet(StringComparer.Ordinal);
        _functions = new(() => program.Classes.Values.OrderBy(c => c.Name, StringComparer.Ordinal).SelectMany(c => c.Methods.Select(m => (m.Symbol, Name: $"{c.Name.Replace("::", ".", StringComparison.Ordinal)}.{m.Name}")))
            .Concat(program.Functions.Values.Select(f => (f.Symbol, Name: f.Name.Replace("::", ".", StringComparison.Ordinal))))
            .DistinctBy(f => f.Symbol).ToDictionary(f => f.Symbol, f => f.Name, StringComparer.Ordinal));
        var taken = new HashSet<string>(StringComparer.Ordinal);
        foreach (string name in program.Classes.Keys.Concat(program.Enums.Keys).Order(StringComparer.Ordinal))
        {
            List<string> parts = Names.Split(name);
            if (Values.ContainsKey(name) || name.StartsWith("port_ptr32<", StringComparison.Ordinal) || parts.Any(p => p == "unnamed" || Names.Part(p) is null)
                || parts.SkipLast(1).Select((_, i) => string.Join("::", parts.Take(i + 1))).Any(Values.ContainsKey))
            {
                continue;
            }

            // A nested class cannot have the name of the one it is in.
            string[] named = [.. parts.Select(p => Names.Part(p)!)];
            for (int i = 1; i < named.Length; i++)
            {
                named[i] += named[i] == named[i - 1] ? "_" : "";
            }

            string full = string.Join('.', named);
            if (taken.Add(full))
            {
                _types[name] = full;
            }
            else
            {
                Console.WriteLine($"left out, its name is taken: {name}");
            }
        }
    }

    /// <summary>The classes written, by name.</summary>
    public IEnumerable<ClassModel> Classes => _program.Classes.Values.Where(c => _types.ContainsKey(c.Name)).OrderBy(c => c.Name, StringComparer.Ordinal);

    public IEnumerable<EnumModel> Enums => _program.Enums.Values.Where(e => _types.ContainsKey(e.Name)).OrderBy(e => e.Name, StringComparer.Ordinal);

    public IEnumerable<GlobalModel> Globals => _program.Globals.Values.OrderBy(g => g.Name, StringComparer.Ordinal).ThenBy(g => g.Symbol, StringComparer.Ordinal);

    public IEnumerable<MethodModel> Functions => _program.Functions.Values.OrderBy(f => f.Name, StringComparer.Ordinal).ThenBy(f => f.Symbol, StringComparer.Ordinal);

    /// <summary>A function by its name for the linker, as a mod writes it: "TMario.decHP".</summary>
    public string NameOf(string symbol) => _functions.Value.GetValueOrDefault(Constructor().Replace(symbol, "${1}4")) ?? symbol;

    public string? ValueOf(string name) => Values.GetValueOrDefault(name);

    /// <summary>The C# class or enum, from the namespace of the library on: "JDrama.TActor".</summary>
    public string? TypeOf(string name) => _types.GetValueOrDefault(name);

    public bool IsClass(string name) => _program.Classes.ContainsKey(name) && _types.ContainsKey(name);

    public ClassModel? Find(string name) => _program.Classes.GetValueOrDefault(name);

    public EnumModel? FindEnum(string name) => _program.Enums.GetValueOrDefault(name);

    /// <summary>The class the C# one derives from: the one at the start of its objects.</summary>
    public ClassModel? BaseOf(ClassModel model) => model.Bases.Find(b => b.Offset == 0) is { } first && IsClass(first.Name) ? Find(first.Name) : null;

    /// <summary>The linker has it: the compiler did not put it whole in those that call it.</summary>
    public bool HasSymbol(string symbol) => _symbols.Contains(symbol)
        || (symbol.Contains("C4E", StringComparison.Ordinal) && (_symbols.Contains(symbol.Replace("C4E", "C1E", StringComparison.Ordinal)) || _symbols.Contains(symbol.Replace("C4E", "C2E", StringComparison.Ordinal))));

    [GeneratedRegex(@"([CD])[0-3](?=E)")]
    private static partial Regex Constructor();

    /// <summary>It is given to functions in a register when it is small enough: it has no copy constructor nor destructor of its own.</summary>
    public bool IsTrivial(string name)
    {
        if (_trivial.TryGetValue(name, out bool known))
        {
            return known;
        }

        _trivial[name] = true;
        ClassModel? model = Find(name);
        string own = Names.Split(name)[^1].Split('<')[0];
        return _trivial[name] = model is null || !(model.Methods.Exists(m => m.Slot >= 0 || m.Name.StartsWith('~')
                || (m.Name == own && m.Parameters is [{ Type: { } only }] && only.Replace("const ", "", StringComparison.Ordinal) == name + "&"))
            || model.Bases.Exists(b => !IsTrivial(b.Name)) || model.Fields.Exists(f => !IsTrivial(f.Type.Split('[')[0])));
    }
}
