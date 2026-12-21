using System.Numerics;

namespace SunNet.Native;

/// <summary>The game's 3 by 4 matrices.</summary>
internal static unsafe class NativeMatrix
{
    /// <summary>How many numbers one has.</summary>
    public const int Size = 12;

    /// <summary>The same transform for <see cref="Vector3.Transform(Vector3, Matrix4x4)"/>, which has the translation in the last row.</summary>
    public static Matrix4x4 Read(float* m) => new(
        m[0], m[4], m[8], 0,
        m[1], m[5], m[9], 0,
        m[2], m[6], m[10], 0,
        m[3], m[7], m[11], 1);

    /// <summary>The other way round.</summary>
    public static void Write(Matrix4x4 matrix, float* m)
    {
        (m[0], m[4], m[8]) = (matrix.M11, matrix.M12, matrix.M13);
        (m[1], m[5], m[9]) = (matrix.M21, matrix.M22, matrix.M23);
        (m[2], m[6], m[10]) = (matrix.M31, matrix.M32, matrix.M33);
        (m[3], m[7], m[11]) = (matrix.M41, matrix.M42, matrix.M43);
    }
}
