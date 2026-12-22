using System.Text.RegularExpressions;

namespace SunNet.Bindings;

/// <summary>The C# types the native layer uses for C ones.</summary>
internal static partial class TypeMap
{
    /// <summary>The structs the library writes by hand, in place of the header's.</summary>
    public static IReadOnlyDictionary<string, string> Handwritten { get; } = new Dictionary<string, string>
    {
        ["SmsVec3"] = "System.Numerics.Vector3",
        ["SmsRect"] = "SunNet.Rect",
        ["SmsPadStatus"] = "SunNet.PadStatus",
        ["SmsCorner"] = "SunNet.Corner",
        ["SmsTexCorner"] = "SunNet.TexturedCorner",
        ["SmsWaterDrop"] = "SunNet.WaterDrop",
    };

    private static readonly Dictionary<string, string> s_types = new()
    {
        ["void"] = "void",
        ["char"] = "byte",
        ["int"] = "int",
        ["float"] = "float",
        ["double"] = "double",
        ["int8_t"] = "sbyte",
        ["uint8_t"] = "byte",
        ["int16_t"] = "short",
        ["uint16_t"] = "ushort",
        ["int32_t"] = "int",
        ["uint32_t"] = "uint",
        ["SmsObject"] = "nint",
        ["SmsImage"] = "uint",
        ["SmsColor"] = "uint",
        ["SmsMesh"] = "uint",
        ["SmsTexture"] = "uint",
        ["SmsBody"] = "uint",
        ["SmsMod"] = "SmsMod",
    };

    public static string Map(string type, HeaderModel model)
    {
        type = Qualifiers().Replace(type, "").Trim();
        if (type.Contains("(*)(", StringComparison.Ordinal))
        {
            return FunctionPointer(type, model);
        }

        // A parameter such as float[3][4] is a pointer to rows: the numbers are what matters here.
        type = RowPointer().Replace(type, "*");
        if (type.EndsWith('*'))
        {
            return Map(type[..^1], model) + "*";
        }

        return s_types.TryGetValue(type, out string? mapped) || Handwritten.TryGetValue(type, out mapped) ? mapped
            : model.FunctionTypes.TryGetValue(type, out string? function) ? Map(function, model)
            : model.Structs.Any(s => s.Name == type) ? type
            : throw new BindingException($"no C# type for {type}");
    }

    /// <summary>The element type and the number of elements of an array, whatever its dimensions.</summary>
    public static (string Element, int Count)? Array(string type)
    {
        Match match = Arrays().Match(type);
        return match.Success
            ? (match.Groups["element"].Value, match.Groups["length"].Captures.Aggregate(1, (count, c) => count * int.Parse(c.Value)))
            : null;
    }

    private static string FunctionPointer(string type, HeaderModel model)
    {
        int split = type.IndexOf("(*)(", StringComparison.Ordinal);
        string[] parameters = Split(type[(split + 4)..^1]);
        // printf-like functions are called with a whole message: no argument follows it.
        IEnumerable<string> mapped = parameters.Where(p => p is not ("void" or "...")).Append(type[..split]).Select(p => Map(p, model));
        return $"delegate* unmanaged[Cdecl]<{string.Join(", ", mapped)}>";
    }

    private static string[] Split(string parameters)
    {
        var parts = new List<string>();
        int depth = 0, start = 0;
        for (int i = 0; i < parameters.Length; i++)
        {
            depth += parameters[i] == '(' ? 1 : parameters[i] == ')' ? -1 : 0;
            if (parameters[i] == ',' && depth == 0)
            {
                parts.Add(parameters[start..i].Trim());
                start = i + 1;
            }
        }

        parts.Add(parameters[start..].Trim());
        return [.. parts.Where(p => p.Length > 0)];
    }

    [GeneratedRegex(@"\b(const|struct)\b")]
    private static partial Regex Qualifiers();

    [GeneratedRegex(@"\s*\(\*\)\[\d+\]")]
    private static partial Regex RowPointer();

    [GeneratedRegex(@"^(?<element>[^\[\(]+?)\s*(\[(?<length>\d+)\])+$")]
    private static partial Regex Arrays();
}
