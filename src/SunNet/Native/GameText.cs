using System.Runtime.InteropServices;
using System.Text;

namespace SunNet.Native;

/// <summary>The names the game gives its objects, in the Japanese encoding of its files (Shift-JIS).</summary>
internal static unsafe partial class GameText
{
    private const uint ShiftJis = 932;

    public static string Read(byte* text)
    {
        if (text is null)
        {
            return "";
        }

        ReadOnlySpan<byte> bytes = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(text);
        if (!OperatingSystem.IsWindows() || Ascii.IsValid(bytes))
        {
            return Encoding.Latin1.GetString(bytes);
        }

        // Never more characters than bytes.
        var name = new char[bytes.Length];
        fixed (char* to = name)
        {
            return new string(to, 0, MultiByteToWideChar(ShiftJis, 0, text, bytes.Length, to, name.Length));
        }
    }

    public static byte[] Bytes(string text)
    {
        if (!OperatingSystem.IsWindows() || Ascii.IsValid(text))
        {
            return Encoding.Latin1.GetBytes(text + '\0');
        }

        var bytes = new byte[(text.Length * 2) + 1];
        fixed (char* from = text)
        fixed (byte* to = bytes)
        {
            _ = WideCharToMultiByte(ShiftJis, 0, from, text.Length, to, bytes.Length - 1, null, null);
        }

        return bytes;
    }

    [LibraryImport("kernel32")]
    private static partial int MultiByteToWideChar(uint codePage, uint flags, byte* from, int fromSize, char* to, int toSize);

    [LibraryImport("kernel32")]
    private static partial int WideCharToMultiByte(uint codePage, uint flags, char* from, int fromSize, byte* to, int toSize, byte* unknown, int* used);
}
