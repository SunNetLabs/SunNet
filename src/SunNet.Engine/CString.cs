using System.Runtime.InteropServices;
using System.Text;

namespace SunNet.Engine;

/// <summary>A text of the game, as its functions take it. A C# text becomes one by itself, and one becomes a C# text.</summary>
/// <remarks>The game writes Japanese in its own way, Shift-JIS. A text given to it stays in memory: the game often keeps it.</remarks>
/// <param name="Address">Where its characters are, 0 for none.</param>
public readonly unsafe record struct CString(nint Address)
{
    private static readonly Dictionary<string, nint> Given = new(StringComparer.Ordinal);
    private static readonly Encoding ShiftJis = CodePagesEncodingProvider.Instance.GetEncoding(932)!;

    /// <summary>Gives a text to the game.</summary>
    /// <param name="text">The text, or null.</param>
    public static implicit operator CString(string? text)
    {
        if (text is null)
        {
            return default;
        }

        lock (Given)
        {
            if (!Given.TryGetValue(text, out nint address))
            {
                byte[] bytes = ShiftJis.GetBytes(text);
                address = (nint)NativeMemory.AllocZeroed((nuint)bytes.Length + 1);
                bytes.CopyTo(new Span<byte>((void*)address, bytes.Length));
                Given[text] = address;
            }

            return new CString(address);
        }
    }

    /// <summary>Reads a text of the game.</summary>
    /// <param name="text">The text.</param>
    public static implicit operator string?(CString text) =>
        text.Address == 0 ? null : ShiftJis.GetString(MemoryMarshal.CreateReadOnlySpanFromNullTerminated((byte*)text.Address));

    /// <summary>The text.</summary>
    public override string ToString() => (string?)this ?? "";
}
