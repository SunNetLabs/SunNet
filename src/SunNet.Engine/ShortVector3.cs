using System.Runtime.InteropServices;

namespace SunNet.Engine;

/// <summary>Three whole numbers, most often the angles of an object: 65536 is a full turn.</summary>
/// <param name="X">The first, around the X axis for angles.</param>
/// <param name="Y">The second, around the Y axis: where an object faces.</param>
/// <param name="Z">The third, around the Z axis.</param>
[StructLayout(LayoutKind.Sequential)]
public record struct ShortVector3(short X, short Y, short Z);
