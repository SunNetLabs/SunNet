using System.Runtime.InteropServices;

namespace SunNet;

/// <summary>A rectangle of the canvas, from its top left.</summary>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Rect(float X, float Y, float Width, float Height);
