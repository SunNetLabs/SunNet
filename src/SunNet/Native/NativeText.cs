using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace SunNet.Native;

/// <summary>Strings to and from the game's UTF-8.</summary>
internal static unsafe class NativeText
{
    private static readonly ConcurrentDictionary<string, nint> Kept = new();

    /// <summary>The text at an address, or null when there is none.</summary>
    public static string? Read(byte* text) => Marshal.PtrToStringUTF8((nint)text);

    /// <summary>The text in memory that stays until the game closes, for the fields of events the game reads after the call.</summary>
    public static byte* Keep(string? text) =>
        text is null ? null : (byte*)Kept.GetOrAdd(text, static t => Marshal.StringToCoTaskMemUTF8(t));
}
