using System.Globalization;
using SunNet.Engine.Symbols;

namespace SunNet.EngineBindings;

/// <summary>The C# of the game's types.</summary>
internal sealed class TypeMap(Catalog catalog)
{
    private const string Prefix = "global::SunNet.Engine.";

    private static readonly Dictionary<string, string> Numbers = new(StringComparer.Ordinal)
    {
        ["char"] = "byte",
        ["s8"] = "sbyte",
        ["u8"] = "byte",
        ["s16"] = "short",
        ["u16"] = "ushort",
        ["s32"] = "int",
        ["u32"] = "uint",
        ["s64"] = "long",
        ["u64"] = "ulong",
        ["f32"] = "float",
        ["f64"] = "double",
    };

    public string? Class(string name) => catalog.IsClass(name) ? Prefix + catalog.TypeOf(name) : null;

    /// <summary>How a parameter is given, or null when it cannot be.</summary>
    public Passing? Parameter(string type)
    {
        bool constant = type.StartsWith("const ", StringComparison.Ordinal);
        string plain = Plain(type);
        if (Simple(plain) is { } simple)
        {
            return simple;
        }

        if (type is "const char*")
        {
            return new Passing("CString", "nint", "$.Address", "new CString($)");
        }

        if (plain.EndsWith('*') || plain.EndsWith('&'))
        {
            string target = plain[..^1];
            if (Class(target) is { } known)
            {
                return new Passing(known, "nint", "To($)", $"At<{known}>($)");
            }

            string? value = Value(target) ?? (target == "bool" ? "bool" : Numbers.GetValueOrDefault(target)) ?? Enum(target);
            if (value is not null)
            {
                return plain.EndsWith('*') ? new Passing(value + "*", "nint", "(nint)$", $"({value}*)$")
                    : constant ? new Passing(value, "nint", "(nint)(&$)", $"*({value}*)$")
                    : new Passing(value, "nint", "(nint)$_", $"ref *({value}*)$") { Before = $"fixed ({value}* $_ = &$)", Modifier = "ref " };
            }

            // The address of a place for an object's own.
            if (target.EndsWith('*'))
            {
                return new Passing("nint*", "nint", "(nint)$", "(nint*)$");
            }

            return target is "f32[4]" && plain.EndsWith('*') ? new Passing("Matrix34*", "nint", "(nint)$", "(Matrix34*)$") : Address();
        }

        return ByValue(plain);
    }

    /// <summary>How what a function returns is taken, or null when it cannot be.</summary>
    public Passing? Return(string type)
    {
        if (type == "void")
        {
            return new Passing("void", "void", "", "$");
        }

        bool constant = type.StartsWith("const ", StringComparison.Ordinal);
        string plain = Plain(type);
        if (plain.EndsWith('&') && Class(plain[..^1]) is null && (Value(plain[..^1]) ?? Numbers.GetValueOrDefault(plain[..^1])) is { } value)
        {
            // The game is given a place that lasts a while: C# has none for a value.
            return constant ? new Passing(value, "nint", "Keep($)", $"*({value}*)$") : new Passing("ref " + value, "nint", $"(nint)System.Runtime.CompilerServices.Unsafe.AsPointer(ref $)", $"ref *({value}*)$");
        }

        return Parameter(type) is { Modifier: "" } parameter ? parameter : null;
    }

    /// <summary>The C# property of a field: its type, how it is read from its address @ and written there, or null.</summary>
    public (string Type, string Get, string? Set)? Field(string type)
    {
        string plain = Plain(type);
        if (plain.EndsWith(']'))
        {
            return Array(plain);
        }

        if (plain == "bool")
        {
            return ("bool", "*@ != 0", "*@ = (byte)(value ? 1 : 0)");
        }

        if ((Numbers.GetValueOrDefault(plain) ?? Value(plain) ?? Enum(plain)) is { } value)
        {
            return (value, $"*({value}*)@", $"*({value}*)@ = value");
        }

        if (type is "const char*" or "char*")
        {
            return ("CString", "*(CString*)@", "*(CString*)@ = value");
        }

        if (plain.StartsWith("port_ptr32<", StringComparison.Ordinal))
        {
            return Class(plain[11..^1].Trim()) is { } narrow
                ? (narrow, $"At<{narrow}>((nint)(*(uint*)@))", "*(uint*)@ = checked((uint)To(value))")
                : ("nint", "(nint)(*(uint*)@)", "*(uint*)@ = checked((uint)value)");
        }

        if (plain.EndsWith('*') || plain.EndsWith('&'))
        {
            if (Class(plain[..^1]) is { } target)
            {
                return (target, $"At<{target}>(*(nint*)@)", "*(nint*)@ = To(value)");
            }

            if (plain.EndsWith("**", StringComparison.Ordinal) && Class(plain[..^2]) is { } pointed)
            {
                return ($"PointersTo<{pointed}>", $"*(PointersTo<{pointed}>*)@", $"*(PointersTo<{pointed}>*)@ = value");
            }

            string? element = plain == "f32[4]*" ? "Matrix34" : Numbers.GetValueOrDefault(plain[..^1]) ?? Value(plain[..^1]);
            return element is null ? ("nint", "*(nint*)@", "*(nint*)@ = value") : ($"{element}*", $"*({element}**)@", $"*({element}**)@ = value");
        }

        return Class(plain) is { } inside ? (inside, $"At<{inside}>((nint)@)", null) : null;
    }

    private static string Plain(string type) => type.StartsWith("const ", StringComparison.Ordinal) ? type[6..] : type;

    private static Passing Address() => new("nint", "nint", "$", "$");

    private Passing? Simple(string plain)
    {
        if (plain == "bool")
        {
            return new Passing("bool", "byte", "(byte)($ ? 1 : 0)", "$ != 0");
        }

        if (Numbers.TryGetValue(plain, out string? number))
        {
            return new Passing(number, number, "$", "$");
        }

        return Enum(plain) is { } known ? new Passing(known, Integer(plain), $"({Integer(plain)})$", $"({known})$") : null;
    }

    private Passing? ByValue(string plain)
    {
        if (catalog.Find(plain) is not { } model)
        {
            return null;
        }

        string? word = !catalog.IsTrivial(plain) ? null : model.Size switch { 1 => "byte", 2 => "ushort", 4 => "uint", 8 => "ulong", _ => null };
        if (Value(plain) is { } value)
        {
            return word is null ? new Passing(value, "nint", "(nint)(&$)", $"*({value}*)$") { IsHidden = true }
                : new Passing(value, word, $"*({word}*)&$", $"*({value}*)&$");
        }

        if (Class(plain) is not { } known)
        {
            return null;
        }

        return word is null
            ? new Passing(known, "nint", "(nint)$_", $"At<{known}>($)") { IsHidden = true, Before = "byte* $_ = stackalloc byte[$.Layout.Size]; $.CopyTo($_);" }
            : new Passing(known, word, $"*({word}*)$.Check()", $"Copy<{known}>((nint)(&$))");
    }

    private string? Value(string plain) => catalog.ValueOf(plain) ?? (plain == "f32[3][4]" ? "Matrix34" : null);

    private string? Enum(string plain) =>
        plain.StartsWith("enum ", StringComparison.Ordinal) && catalog.FindEnum(plain[5..]) is not null && catalog.TypeOf(plain[5..]) is { } known ? Prefix + known : null;

    private string Integer(string plain) => Numbers[catalog.FindEnum(plain[5..])!.Type];

    private (string, string, string?)? Array(string plain)
    {
        int bracket = plain.IndexOf('[', StringComparison.Ordinal);
        string element = Plain(plain[..bracket]);
        int[] lengths = [.. plain[(bracket + 1)..^1].Split("][").Select(l => int.TryParse(l, CultureInfo.InvariantCulture, out int length) ? length : 0)];
        if (element == "f32" && lengths is [.. int[] many, 3, 4])
        {
            return many.Length == 0 ? ("Matrix34", "*(Matrix34*)@", "*(Matrix34*)@ = value") : Span("Matrix34", many);
        }

        if (lengths.Contains(0))
        {
            return null;
        }

        if (element == "char*")
        {
            return Span("CString", lengths);
        }

        string count = Count(lengths);
        if (element.EndsWith('*'))
        {
            return Class(element[..^1]) is { } target ? ($"PointerArray<{target}>", $"new((nint)@, {count})", null) : Span("nint", lengths);
        }

        if ((element == "bool" ? "bool" : Numbers.GetValueOrDefault(element) ?? Value(element) ?? Enum(element)) is { } value)
        {
            return Span(value, lengths);
        }

        return element.StartsWith("port_ptr32<", StringComparison.Ordinal) ? Span("uint", lengths)
            : Class(element) is { } known ? ($"ObjectArray<{known}>", $"new((nint)@, {count})", null) : null;
    }

    private static (string, string, string?) Span(string element, int[] lengths) => ($"Span<{element}>", $"new(@, {Count(lengths)})", null);

    private static string Count(int[] lengths) => lengths.Aggregate(1, (all, l) => all * l).ToString(CultureInfo.InvariantCulture);
}
