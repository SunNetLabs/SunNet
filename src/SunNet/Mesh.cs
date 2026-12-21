using System.Numerics;
using SunNet.Hosting;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>A model of the mod's own, made of triangles whose corners have their colours. The game frees those left when the mod is unloaded.</summary>
public sealed unsafe class Mesh : IDisposable
{
    private uint _handle;

    /// <summary>Makes a model.</summary>
    /// <param name="corners">Its corners: each three are a triangle.</param>
    public Mesh(ReadOnlySpan<Corner> corners)
    {
        Triangles.Check(corners.Length);
        fixed (Corner* from = corners)
        {
            _handle = Table->Models->Create(Self, from, corners.Length);
        }

        if (_handle == 0)
        {
            throw new InvalidOperationException("The game cannot make this model.");
        }

        Undo.Note(this, Dispose);
    }

    /// <summary>Draws it for this tick: ask each tick.</summary>
    /// <param name="place">Its place, turn and size in the frame.</param>
    /// <param name="frame">What it goes with: the world, or a player's FLUDD.</param>
    /// <param name="player">Whose FLUDD, in split screen: 0 or 1.</param>
    public bool Draw(Matrix4x4 place, ModelFrame frame = ModelFrame.World, int player = 0)
    {
        float* rows = stackalloc float[NativeMatrix.Size];
        NativeMatrix.Write(place, rows);
        return Table->Models->Draw(_handle, (int)frame, player, rows) != 0;
    }

    /// <summary>Frees it.</summary>
    public void Dispose()
    {
        if (_handle != 0)
        {
            Table->Models->Destroy(Self, _handle);
            _handle = 0;
            Undo.Forget(this);
        }
    }
}
