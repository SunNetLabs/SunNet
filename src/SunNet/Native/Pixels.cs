namespace SunNet.Native;

/// <summary>Pictures given to the game, which trusts their size.</summary>
internal static class Pixels
{
    public static void Check(ReadOnlySpan<byte> rgba, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (rgba.Length != (long)width * height * 4)
        {
            throw new ArgumentException($"A picture of {width} by {height} has {(long)width * height * 4} bytes, not {rgba.Length}.", nameof(rgba));
        }
    }
}
