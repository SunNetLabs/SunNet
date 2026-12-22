using System.Numerics;
using SunNet.Hosting;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>A solid shape of the mod's own that moves: a lift, a raft. Mario stands on it, goes up and down with it, and bumps into it; what slides goes from under him. It is not seen: draw a <see cref="Mesh"/> with it. Mod API 1.9.</summary>
/// <remarks>It lasts for the stage: make it anew in <see cref="Events.StageLoaded"/>.</remarks>
public sealed unsafe class SolidBody : IDisposable
{
    /// <summary>The most triangles one has.</summary>
    public const int MaxTriangles = 1024;

    private static readonly HashSet<SolidBody> Made = [];

    private static IDisposable? _stages;

    private uint _handle;

    /// <summary>Makes a shape. It is solid once it is placed.</summary>
    /// <param name="corners">Its corners: each three are a triangle, counterclockwise seen from the side Mario is on.</param>
    /// <param name="groundType">What its ground is, as the game numbers it: 0 plain, 3 ice, 0x100 water.</param>
    /// <exception cref="NotSupportedException">The game is older.</exception>
    /// <exception cref="InvalidOperationException">No stage is loaded, or there are too many.</exception>
    public SolidBody(ReadOnlySpan<Vector3> corners, uint groundType = 0)
    {
        Triangles.Check(corners.Length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(corners.Length, MaxTriangles * 3, nameof(corners));
        Need(Table->Bodies);
        fixed (Vector3* from = corners)
        {
            _handle = Table->Bodies->Create(Self, from, corners.Length / 3, groundType);
        }

        if (_handle == 0)
        {
            throw new InvalidOperationException("The game cannot make this shape: is a stage loaded?");
        }

        // The game would give the number of one gone with its stage to another.
        _stages ??= Events.Subscribe<StageLoadingEvent>(static _ => RemoveAll());
        Undo.Note(typeof(SolidBody), static () =>
        {
            RemoveAll();
            _stages = null;
        });
        _ = Made.Add(this);
    }

    /// <summary>It is gone, with its stage or by <see cref="Dispose"/>.</summary>
    public bool IsGone => _handle == 0;

    /// <summary>Puts it somewhere: it stays there until it is placed again.</summary>
    /// <param name="place">Its place, turn and size.</param>
    /// <returns>False when it is gone.</returns>
    public bool Place(Matrix4x4 place)
    {
        float* rows = stackalloc float[NativeMatrix.Size];
        NativeMatrix.Write(place, rows);
        return !IsGone && Table->Bodies->Place(_handle, rows) != 0;
    }

    /// <summary>Takes it out of the world until it is placed again.</summary>
    /// <returns>False when it is gone.</returns>
    public bool Hide() => !IsGone && Table->Bodies->Hide(_handle) != 0;

    /// <summary>Mario stands on it.</summary>
    /// <param name="player">Whose Mario, in split screen: 0 or 1.</param>
    public bool IsStoodOn(int player = 0) => !IsGone && Table->Bodies->Standing(_handle, player) != 0;

    /// <summary>Removes it.</summary>
    public void Dispose()
    {
        if (!IsGone)
        {
            _ = Table->Bodies->Destroy(Self, _handle);
            _handle = 0;
            _ = Made.Remove(this);
        }
    }

    private static void RemoveAll()
    {
        foreach (SolidBody body in Made.ToArray())
        {
            body.Dispose();
        }
    }
}
