using System.Runtime.InteropServices;

namespace SunNet.Engine;

/// <summary>A colour as the game keeps it. It becomes a <see cref="Color"/> by itself, and the other way.</summary>
/// <param name="R">How red it is, to 255.</param>
/// <param name="G">How green it is.</param>
/// <param name="B">How blue it is.</param>
/// <param name="A">How opaque it is.</param>
[StructLayout(LayoutKind.Sequential)]
public record struct GXColor(byte R, byte G, byte B, byte A)
{
    /// <summary>The colour for the game.</summary>
    /// <param name="color">The colour.</param>
    public static implicit operator GXColor(Color color) => new(color.R, color.G, color.B, color.A);

    /// <summary>The colour of the game.</summary>
    /// <param name="color">The colour.</param>
    public static implicit operator Color(GXColor color) => new(color.R, color.G, color.B, color.A);
}
