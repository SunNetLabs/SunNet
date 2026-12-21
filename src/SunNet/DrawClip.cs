using static SunNet.Native.NativeApi;

namespace SunNet;

/// <summary>Keeps what is drawn inside a rectangle until it is disposed of.</summary>
public readonly unsafe ref struct DrawClip
{
    internal DrawClip(Rect area) => Table->Draw->ClipPush(area.X, area.Y, area.Width, area.Height);

    /// <summary>Draws outside of the rectangle again.</summary>
    public void Dispose() => Table->Draw->ClipPop();
}
