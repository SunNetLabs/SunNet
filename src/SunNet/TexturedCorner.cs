using System.Numerics;
using System.Runtime.InteropServices;

namespace SunNet;

/// <summary>A corner of a triangle with a picture.</summary>
/// <param name="position">Where it is.</param>
/// <param name="picture">Where it is in the picture: 0 to 1 across it, from its top left, repeating past.</param>
/// <param name="color">Its colour, times the picture's.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly struct TexturedCorner(Vector3 position, Vector2 picture, Color color)
{
    private readonly float _x = position.X;
    private readonly float _y = position.Y;
    private readonly float _z = position.Z;
    private readonly float _u = picture.X;
    private readonly float _v = picture.Y;
    private readonly byte _r = color.R;
    private readonly byte _g = color.G;
    private readonly byte _b = color.B;
    private readonly byte _a = color.A;

    /// <summary>Where it is.</summary>
    public Vector3 Position => new(_x, _y, _z);

    /// <summary>Where it is in the picture.</summary>
    public Vector2 Picture => new(_u, _v);

    /// <summary>Its colour.</summary>
    public Color Color => new(_r, _g, _b, _a);
}
