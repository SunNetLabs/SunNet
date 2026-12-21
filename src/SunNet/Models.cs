using System.Numerics;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>Draws triangles in the world for a tick: ask each tick. A model kept from a tick to the next is a <see cref="Mesh"/>.</summary>
public static unsafe class Models
{
    /// <summary>Draws triangles in their colours.</summary>
    /// <param name="corners">Their corners, in the world.</param>
    public static bool DrawTriangles(ReadOnlySpan<Corner> corners)
    {
        Triangles.Check(corners.Length);
        fixed (Corner* from = corners)
        {
            return Table->Models->DrawTriangles(from, corners.Length) != 0;
        }
    }

    /// <summary>Draws triangles with a picture. In a handler of <see cref="Events.DrawScene"/> they are drawn at once, in that view.</summary>
    /// <param name="corners">Their corners, in the world.</param>
    /// <param name="texture">The picture, or null for their colours alone.</param>
    /// <param name="blend">How they cover what is behind them.</param>
    public static bool DrawTriangles(ReadOnlySpan<TexturedCorner> corners, Texture? texture, BlendMode blend = BlendMode.Solid)
    {
        Triangles.Check(corners.Length);
        fixed (TexturedCorner* from = corners)
        {
            return Table->Models->DrawTextured(from, corners.Length, texture?.Handle ?? 0, (int)blend) != 0;
        }
    }

    /// <summary>Where a frame was last drawn in the world, or null when it is not there.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="player">Whose, in split screen: 0 or 1.</param>
    public static Matrix4x4? PlaceOf(ModelFrame frame, int player = 0)
    {
        if (frame == ModelFrame.World)
        {
            return Matrix4x4.Identity;
        }

        float* rows = stackalloc float[NativeMatrix.Size];
        return Table->Models->Frame((int)frame, player, rows) != 0 ? NativeMatrix.Read(rows) : null;
    }

    /// <summary>Leaves FLUDD out of the drawing for this tick, for a model of the mod in its place.</summary>
    /// <param name="held">Where it is held in view.</param>
    /// <param name="back">Where it is on his back.</param>
    /// <param name="player">Whose, in split screen: 0 or 1.</param>
    public static void HideFludd(bool held = true, bool back = true, int player = 0) => Table->Models->HideFludd(
        player, (held ? 1 << (int)ModelFrame.Held : 0) | (back ? 1 << (int)ModelFrame.Back : 0));
}
