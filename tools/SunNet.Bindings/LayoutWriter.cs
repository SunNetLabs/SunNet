using System.Text;

namespace SunNet.Bindings;

/// <summary>Writes the sizes and offsets clang gives the C structs, for the tests to hold the C# ones to.</summary>
internal static class LayoutWriter
{
    public static string Write(HeaderModel model)
    {
        var text = new StringBuilder(Naming.FileHeader("using SunNet.Native;\n\nnamespace SunNet.Tests;"));
        text.Append("\n/// <summary>Each struct: its C# type, its size and the offsets of its fields in C.</summary>\ninternal static class NativeLayouts\n{\n");
        text.Append("    public static readonly (System.Type Type, int Size, int[] Offsets)[] All =\n    [\n");
        foreach (CStruct type in model.Structs)
        {
            text.Append($"        (typeof({TypeMap.Handwritten.GetValueOrDefault(type.Name, type.Name)}), {type.Size}, [{string.Join(", ", type.Fields.Select(f => f.Offset))}]),\n");
        }

        return text.Append("    ];\n}\n").ToString();
    }
}
