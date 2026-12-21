using System.Globalization;

namespace SunNet.Engine.Symbols;

/// <summary>What must stay the same in a field for the generated code to read it.</summary>
internal static class TypeShape
{
    /// <summary>A pointer is a pointer whatever it points to, and an enum the integer it is kept in: these change as the game is understood.</summary>
    public static string Of(FieldModel field)
    {
        string type = field.Type.Replace("const ", "", StringComparison.Ordinal);
        int array = type.EndsWith(']') ? type.IndexOf('[', StringComparison.Ordinal) : type.Length;
        string element = type[..array];
        element = element.EndsWith("::", StringComparison.Ordinal) ? "member"
            : element.EndsWith('*') || element.EndsWith('&') ? "*"
            : element.StartsWith("enum ", StringComparison.Ordinal) ? "enum"
            : element.Replace(' ', '_');
        return element + type[array..] + (field.Bits > 0 ? string.Create(CultureInfo.InvariantCulture, $":{field.Bit}:{field.Bits}") : "");
    }
}
