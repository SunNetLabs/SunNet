using System.Numerics;
using System.Runtime.InteropServices;

namespace SunNet;

/// <summary>A corner of a triangle of a mod's own model, with its colour.</summary>
/// <param name="position">Where it is.</param>
/// <param name="color">Its colour.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly struct Corner(Vector3 position, Color color)
{
    private readonly float _x = position.X;
    private readonly float _y = position.Y;
    private readonly float _z = position.Z;
    private readonly byte _r = color.R;
    private readonly byte _g = color.G;
    private readonly byte _b = color.B;
    private readonly byte _a = color.A;

    /// <summary>Where it is.</summary>
    public Vector3 Position => new(_x, _y, _z);

    /// <summary>Its colour.</summary>
    public Color Color => new(_r, _g, _b, _a);
}
