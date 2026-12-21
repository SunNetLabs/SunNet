using System.Numerics;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>The camera, as it last drew the game. <see cref="Events.Camera"/> is where to change it.</summary>
public static unsafe class Camera
{
    /// <summary>There is a camera.</summary>
    public static bool Exists => Get().Valid != 0;

    /// <summary>Where it is.</summary>
    public static Vector3 Position => Get().Position;

    /// <summary>What it looks at.</summary>
    public static Vector3 Target => Get().Target;

    /// <summary>Which way is up for it.</summary>
    public static Vector3 Up => Get().Up;

    /// <summary>How much it sees from top to bottom, in degrees.</summary>
    public static float FieldOfView => Get().Fovy;

    /// <summary>The width of its picture over its height.</summary>
    public static float Aspect => Get().Aspect;

    /// <summary>How near and how far it sees.</summary>
    public static (float Near, float Far) Depth
    {
        get
        {
            SmsCamera camera = Get();
            return (camera.NearZ, camera.FarZ);
        }
    }

    /// <summary>The world to the camera, for <see cref="Vector3.Transform(Vector3, Matrix4x4)"/>.</summary>
    public static Matrix4x4 View
    {
        get
        {
            SmsCamera camera = Get();
            return NativeMatrix.Read(camera.View);
        }
    }

    /// <summary>The camera to the picture, for <see cref="Vector4.Transform(Vector4, Matrix4x4)"/>.</summary>
    public static Matrix4x4 Projection
    {
        get
        {
            SmsCamera camera = Get();
            return Matrix4x4.Transpose(*(Matrix4x4*)camera.Proj);
        }
    }

    /// <summary>Where a place of the world is on the canvas.</summary>
    /// <param name="position">The place.</param>
    /// <returns>Null when it is behind the camera.</returns>
    public static Vector2? ToCanvas(Vector3 position)
    {
        float x, y;
        return Table->Camera->WorldToCanvas(&position, &x, &y, null) != 0 ? new Vector2(x, y) : null;
    }

    private static SmsCamera Get()
    {
        var camera = new SmsCamera { Size = (uint)sizeof(SmsCamera) };
        return Table->Camera->Get(&camera) != 0 ? camera : default;
    }
}
