using SunNet.Hosting;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>A picture to lay on triangles of the world, repeating across them. The game frees those left when the mod is unloaded.</summary>
public sealed unsafe class Texture : IDisposable
{
    private readonly int _width;
    private readonly int _height;

    /// <summary>Makes a picture.</summary>
    /// <param name="rgba">The red, green, blue and alpha of each pixel, from the top left.</param>
    /// <param name="width">Its width: a power of two, 512 at most.</param>
    /// <param name="height">Its height: a power of two, 512 at most.</param>
    public Texture(ReadOnlySpan<byte> rgba, int width, int height)
    {
        Pixels.Check(rgba, width, height);
        _width = width;
        _height = height;
        fixed (byte* pixels = rgba)
        {
            Handle = Table->Models->TextureCreate(Self, pixels, width, height);
        }

        if (Handle == 0)
        {
            throw new InvalidOperationException($"The game cannot make a picture of {width} by {height}: it takes powers of two up to 512.");
        }

        Undo.Note(this, Dispose);
    }

    internal uint Handle { get; private set; }

    /// <summary>Changes it, at the same size.</summary>
    /// <param name="rgba">Its new pixels.</param>
    public bool Update(ReadOnlySpan<byte> rgba)
    {
        Pixels.Check(rgba, _width, _height);
        fixed (byte* pixels = rgba)
        {
            return Table->Models->TextureUpdate(Self, Handle, pixels) != 0;
        }
    }

    /// <summary>Frees it.</summary>
    public void Dispose()
    {
        if (Handle != 0)
        {
            Table->Models->TextureDestroy(Self, Handle);
            Handle = 0;
            Undo.Forget(this);
        }
    }
}
