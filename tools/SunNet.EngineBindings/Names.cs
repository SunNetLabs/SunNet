using System.Text;
using System.Text.RegularExpressions;

namespace SunNet.EngineBindings;

/// <summary>The names of the game's classes, for C#: the same, but for what C# cannot write.</summary>
internal static partial class Names
{
    private static readonly HashSet<string> Keywords =
    [
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue", "decimal", "default",
        "delegate", "do", "double", "else", "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto",
        "if", "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out",
        "override", "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc",
        "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using",
        "virtual", "void", "volatile", "while", "field", "value",
    ];

    /// <summary>The parts of "JDrama::TViewObjPtrListT&lt;THitActor, JDrama::TViewObj&gt;", split where the namespaces are.</summary>
    public static List<string> Split(string name)
    {
        var parts = new List<string>();
        int depth = 0, start = 0;
        for (int i = 0; i < name.Length; i++)
        {
            depth += name[i] is '<' or '(' ? 1 : name[i] is '>' or ')' ? -1 : 0;
            if (depth == 0 && name[i] == ':' && i + 1 < name.Length && name[i + 1] == ':')
            {
                parts.Add(name[start..i]);
                start = i + 2;
                i++;
            }
        }

        parts.Add(name[start..]);
        return parts;
    }

    /// <summary>One part: TParamRT&lt;float&gt; is TParamRT_f32. Null when C# has no way to write it.</summary>
    public static string? Part(string part)
    {
        string text = part;
        foreach ((string from, string to) in new[]
        {
            ("short unsigned int", "u16"), ("long long unsigned int", "u64"), ("unsigned char", "u8"), ("unsigned int", "u32"), ("short int", "s16"),
            ("long long int", "s64"), ("signed char", "s8"), ("float", "f32"), ("double", "f64"),
        })
        {
            text = text.Replace(from, to, StringComparison.Ordinal);
        }

        text = IntWord().Replace(text, "s32");
        var clean = new StringBuilder();
        foreach (char c in Qualifier().Replace(text, "").Replace("*", "Ptr", StringComparison.Ordinal))
        {
            if (char.IsAsciiLetterOrDigit(c) || c == '_')
            {
                clean.Append(c);
            }
            else if (c is '<' or ',')
            {
                clean.Append('_');
            }
            else if (c is not ('>' or ' '))
            {
                return null;
            }
        }

        string name = clean.ToString();
        return name.Length == 0 || char.IsDigit(name[0]) ? null : name;
    }

    /// <summary>A member or a parameter, that no keyword of C# is.</summary>
    public static string Safe(string name) => Keywords.Contains(name) ? "@" + name : name;

    public static bool IsIdentifier(string name) => Identifier().IsMatch(name);

    [GeneratedRegex(@"\bint\b")]
    private static partial Regex IntWord();

    [GeneratedRegex(@"\w+::")]
    private static partial Regex Qualifier();

    [GeneratedRegex(@"^[A-Za-z_]\w*$")]
    private static partial Regex Identifier();
}
