using System.Runtime.InteropServices;

namespace SunNet.Engine;

/// <summary>A colour of the game that may go past black and white, as those its materials reckon with.</summary>
/// <param name="R">How red it is, -1024 to 1023.</param>
/// <param name="G">How green it is.</param>
/// <param name="B">How blue it is.</param>
/// <param name="A">How opaque it is.</param>
[StructLayout(LayoutKind.Sequential)]
public record struct GXColorS10(short R, short G, short B, short A);
