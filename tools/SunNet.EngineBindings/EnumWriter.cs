using System.Text;
using SunNet.Engine.Symbols;

namespace SunNet.EngineBindings;

/// <summary>Writes the C# enum of one of the game's.</summary>
internal static class EnumWriter
{
    public static string Write(EnumModel model, string type, string indent)
    {
        string integer = model.Type switch { "s8" => "sbyte", "u8" or "char" => "byte", "s16" => "short", "u16" => "ushort", "s32" => "int", "s64" => "long", "u64" => "ulong", _ => "uint" };
        var text = new StringBuilder();
        _ = text.Append(indent).AppendLine($"/// <summary>{model.Name.Replace("<", "&lt;", StringComparison.Ordinal).Replace(">", "&gt;", StringComparison.Ordinal)}</summary>")
            .Append(indent).AppendLine($"public enum {type[(type.LastIndexOf('.') + 1)..]} : {integer}").Append(indent).AppendLine("{");
        foreach ((string name, long value) in model.Values.DistinctBy(v => v.Name))
        {
            _ = text.Append(indent).AppendLine($"    /// <summary>{value}</summary>").Append(indent).AppendLine($"    {Names.Safe(name)} = {(integer == "uint" ? (uint)value : value)},");
        }

        return text.Append(indent).AppendLine("}").ToString();
    }
}
