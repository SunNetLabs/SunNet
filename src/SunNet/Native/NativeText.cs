using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Unicode;

namespace SunNet.Native;

/// <summary>Strings to and from the game's UTF-8.</summary>
internal static unsafe class NativeText
{
    private static readonly ConcurrentDictionary<string, nint> Kept = new();

    /// <summary>The text at an address, or null when there is none.</summary>
    public static string? Read(byte* text) => Marshal.PtrToStringUTF8((nint)text);

    /// <summary>The text of a fixed field, up to its end or its first zero.</summary>
    public static string Read(byte* text, int size)
    {
        var bytes = new ReadOnlySpan<byte>(text, size);
        int end = bytes.IndexOf((byte)0);
        return Encoding.UTF8.GetString(end < 0 ? bytes : bytes[..end]);
    }

    /// <summary>The text of a fixed field the game took from a file as it is: UTF-8, or Latin-1, the letters of the game's own font.</summary>
    public static string ReadFromFile(byte* text, int size)
    {
        var bytes = new ReadOnlySpan<byte>(text, size);
        int end = bytes.IndexOf((byte)0);
        bytes = end < 0 ? bytes : bytes[..end];

        // The game cuts what is too long, maybe in the middle of a letter. A lone last byte is a letter of Latin-1, unless the text before it is UTF-8.
        int most = bytes.Length >= size - 1 && !Utf8.IsValid(bytes) ? Math.Min(3, bytes.Length) : 0;
        for (int left = 1; left <= most; left++)
        {
            ReadOnlySpan<byte> rest = bytes[..^left];
            if (Utf8.IsValid(rest) && !Ascii.IsValid(rest))
            {
                return Encoding.UTF8.GetString(rest);
            }
        }

        return Decode(bytes);
    }

    /// <summary>The text at an address, as <see cref="ReadFromFile(byte*, int)"/> reads it, or null when there is none.</summary>
    public static string? ReadFromFile(byte* text) => text is null ? null : Decode(MemoryMarshal.CreateReadOnlySpanFromNullTerminated(text));

    private static string Decode(ReadOnlySpan<byte> text) => (Utf8.IsValid(text) ? Encoding.UTF8 : Encoding.Latin1).GetString(text);

    /// <summary>The text as the game takes it for a call, to be pinned with fixed. Null stays null.</summary>
    public static byte[]? Bytes(string? text) => text is null ? null : Encoding.UTF8.GetBytes(text + '\0');

    /// <summary>The text in memory that stays until the game closes, for the fields of events the game reads after the call.</summary>
    public static byte* Keep(string? text) =>
        text is null ? null : (byte*)Kept.GetOrAdd(text, static t => Marshal.StringToCoTaskMemUTF8(t));
}
