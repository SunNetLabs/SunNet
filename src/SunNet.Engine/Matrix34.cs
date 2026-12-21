using System.Numerics;
using System.Runtime.InteropServices;

namespace SunNet.Engine;

/// <summary>A place, a rotation and a size, as the game keeps them: three rows of four numbers, the place in the last column.</summary>
[StructLayout(LayoutKind.Sequential)]
public record struct Matrix34
{
    /// <summary>The first row: what goes to X.</summary>
    public Vector4 X { get; set; }

    /// <summary>The second row: what goes to Y.</summary>
    public Vector4 Y { get; set; }

    /// <summary>The third row: what goes to Z.</summary>
    public Vector4 Z { get; set; }

    /// <summary>The place.</summary>
    public Vector3 Position
    {
        readonly get => new(X.W, Y.W, Z.W);
        set => (X, Y, Z) = (X with { W = value.X }, Y with { W = value.Y }, Z with { W = value.Z });
    }

    /// <summary>The same for the mathematics of .NET, that writes it the other way round.</summary>
    /// <param name="matrix">The game's.</param>
    public static implicit operator Matrix4x4(Matrix34 matrix) =>
        Matrix4x4.Transpose(new Matrix4x4(matrix.X.X, matrix.X.Y, matrix.X.Z, matrix.X.W, matrix.Y.X, matrix.Y.Y, matrix.Y.Z, matrix.Y.W, matrix.Z.X, matrix.Z.Y, matrix.Z.Z, matrix.Z.W, 0, 0, 0, 1));

    /// <summary>The same for the game. What the last column of .NET's has is lost.</summary>
    /// <param name="matrix">The one of .NET.</param>
    public static implicit operator Matrix34(Matrix4x4 matrix) => new()
    {
        X = new Vector4(matrix.M11, matrix.M21, matrix.M31, matrix.M41),
        Y = new Vector4(matrix.M12, matrix.M22, matrix.M32, matrix.M42),
        Z = new Vector4(matrix.M13, matrix.M23, matrix.M33, matrix.M43),
    };
}
