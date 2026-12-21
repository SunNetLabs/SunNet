using System.Numerics;

namespace SunNet.Native;

/// <summary>The game's 3 by 4 matrices.</summary>
internal static unsafe class NativeMatrix
{
    /// <summary>The same transform for <see cref="Vector3.Transform(Vector3, Matrix4x4)"/>, which has the translation in the last row.</summary>
    public static Matrix4x4 Read(float* m) => new(
        m[0], m[4], m[8], 0,
        m[1], m[5], m[9], 0,
        m[2], m[6], m[10], 0,
        m[3], m[7], m[11], 1);
}
