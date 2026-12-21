using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;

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

    /// <summary>The text as the game takes it for a call, to be pinned with fixed. Null stays null.</summary>
    public static byte[]? Bytes(string? text) => text is null ? null : Encoding.UTF8.GetBytes(text + '\0');

    /// <summary>The text in memory that stays until the game closes, for the fields of events the game reads after the call.</summary>
    public static byte* Keep(string? text) =>
        text is null ? null : (byte*)Kept.GetOrAdd(text, static t => Marshal.StringToCoTaskMemUTF8(t));
}
