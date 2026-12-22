using SunNet.Hosting;
using SunNet.Native;
using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>An image to draw over the game. The game frees those left when the mod is unloaded.</summary>
public sealed unsafe class Image : IDisposable
{
    private Image(uint handle)
    {
        Handle = handle;
        Undo.Note(this, Dispose);
        int width, height;
        _ = Table->Draw->ImageSize(handle, &width, &height);
        Width = width;
        Height = height;
    }

    /// <summary>Its width, in pixels.</summary>
    public int Width { get; }

    /// <summary>Its height, in pixels.</summary>
    public int Height { get; }

    internal uint Handle { get; private set; }

    /// <summary>Loads an image: PNG, JPEG, TGA or BMP.</summary>
    /// <param name="path">Its path in the mod's folder: "assets/heart.png".</param>
    /// <exception cref="FileNotFoundException">The game cannot load it.</exception>
    public static Image Load(string path)
    {
        fixed (byte* text = NativeText.Bytes(path))
        {
            uint handle = Table->Draw->ImageLoad(Self, text);
            return handle != 0 ? new Image(handle) : throw new FileNotFoundException("The game cannot load this image.", path);
        }
    }

    /// <summary>Loads a picture of the game from the player's own disc: a mod shows it without carrying it. Load it once. Mod API 1.9.</summary>
    /// <param name="file">The file of the disc: "data/game_6.szs".</param>
    /// <param name="member">The picture in that file when it is an archive: "timg/x.bti".</param>
    /// <exception cref="FileNotFoundException">There is no such picture.</exception>
    /// <exception cref="NotSupportedException">The game is older.</exception>
    public static Image FromDisc(string file, string? member = null)
    {
        Need(Table->Draw, &Table->Draw->ImageFromDisc);
        fixed (byte* path = NativeText.Bytes(file))
        fixed (byte* inside = NativeText.Bytes(member))
        {
            uint handle = Table->Draw->ImageFromDisc(Self, path, inside);
            return handle != 0 ? new Image(handle) : throw new FileNotFoundException("The disc has no such picture.", member is null ? file : $"{file}/{member}");
        }
    }

    /// <summary>Makes an image from pixels.</summary>
    /// <param name="rgba">The red, green, blue and alpha of each pixel, from the top left.</param>
    /// <param name="width">Its width.</param>
    /// <param name="height">Its height.</param>
    public static Image Create(ReadOnlySpan<byte> rgba, int width, int height)
    {
        Pixels.Check(rgba, width, height);
        fixed (byte* pixels = rgba)
        {
            uint handle = Table->Draw->ImageCreate(Self, pixels, width, height);
            return handle != 0 ? new Image(handle) : throw new InvalidOperationException("The game cannot make this image.");
        }
    }

    /// <summary>Frees it.</summary>
    public void Dispose()
    {
        if (Handle != 0)
        {
            Table->Draw->ImageFree(Self, Handle);
            Handle = 0;
            Undo.Forget(this);
        }
    }
}
