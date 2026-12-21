using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using SunNet.Engine.Symbols;

namespace SunNet.Engine;

/// <summary>Writes what an object of the game holds.</summary>
internal static unsafe class FieldDump
{
    public static string Write(nint address, string name)
    {
        var text = new StringBuilder();
        Write((byte*)address, name, 0, text);
        return text.ToString();
    }

    private static void Write(byte* start, string name, int offset, StringBuilder text)
    {
        ClassModel model = GameProgram.Current.GetClass(name);
        foreach (BaseModel parent in model.Bases.Where(b => b.Offset >= 0))
        {
            Write(start + parent.Offset, parent.Name, offset + parent.Offset, text);
        }

        foreach (FieldModel field in model.Fields)
        {
            _ = text.Append(CultureInfo.InvariantCulture, $"{offset + field.Offset,4:X} {name}::{field.Name} ({field.Type}) = {Read(start + field.Offset, field)}\n");
        }
    }

    /// <summary>A text that may be none: the field may hold anything.</summary>
    private static string ReadText(nint address)
    {
        const int Most = 64;
        byte* copy = stackalloc byte[Most + 1];
        new Span<byte>(copy, Most + 1).Clear();
        nuint read;
        for (int i = 0; i < Most && ReadProcessMemory(-1, address + i, copy + i, 1, &read) != 0 && copy[i] != 0; i++)
        {
        }

        return address == 0 ? "null" : $"\"{new CString((nint)copy)}\"";
    }

    [DllImport("kernel32")]
    private static extern int ReadProcessMemory(nint process, nint from, byte* to, nuint size, nuint* read);

    private static string Read(byte* at, FieldModel field)
    {
        string type = field.Type.StartsWith("const ", StringComparison.Ordinal) && !field.Type.EndsWith('*') ? field.Type[6..] : field.Type;
        return field.Bits > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{(*(uint*)at >> field.Bit) & (uint)((1L << field.Bits) - 1)}")
            : type switch
            {
                "bool" => *at != 0 ? "true" : "false",
                "char" or "u8" => (*at).ToString(CultureInfo.InvariantCulture),
                "s8" => (*(sbyte*)at).ToString(CultureInfo.InvariantCulture),
                "s16" => (*(short*)at).ToString(CultureInfo.InvariantCulture),
                "u16" => string.Create(CultureInfo.InvariantCulture, $"{*(ushort*)at} (0x{*(ushort*)at:X})"),
                "s32" => (*(int*)at).ToString(CultureInfo.InvariantCulture),
                "u32" => string.Create(CultureInfo.InvariantCulture, $"{*(uint*)at} (0x{*(uint*)at:X})"),
                "f32" => (*(float*)at).ToString(CultureInfo.InvariantCulture),
                "f64" => (*(double*)at).ToString(CultureInfo.InvariantCulture),
                "const char*" => ReadText(*(nint*)at),
                "JGeometry::TVec3<float>" or "Vec" => (*(Vector3*)at).ToString(null, CultureInfo.InvariantCulture),
                _ when type.EndsWith('*') || type.EndsWith('&') || type is "fn" => *(nint*)at == 0 ? "null" : string.Create(CultureInfo.InvariantCulture, $"0x{*(nint*)at:X}"),
                _ when type.StartsWith("enum ", StringComparison.Ordinal) => (*(int*)at).ToString(CultureInfo.InvariantCulture),
                _ => "...",
            };
    }
}
