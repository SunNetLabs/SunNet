using System.Runtime.InteropServices;

namespace SunNet.GameRunner;

/// <summary>STARTUPINFOW.</summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct StartupInfo
{
    public int Size;
    public char* Reserved;
    public char* Desktop;
    public char* Title;
    public int X;
    public int Y;
    public int Width;
    public int Height;
    public int Columns;
    public int Rows;
    public int Fill;
    public int Flags;
    public short ShowWindow;
    public short ReservedSize;
    public byte* ReservedData;
    public nint Input;
    public nint Output;
    public nint Error;
}
