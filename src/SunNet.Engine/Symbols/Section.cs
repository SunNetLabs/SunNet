namespace SunNet.Engine.Symbols;

/// <summary>A part of the game's file.</summary>
/// <param name="start">Its first byte.</param>
/// <param name="length">Its length.</param>
internal readonly unsafe struct Section(byte* start, long length)
{
    public byte* Start { get; } = start;

    public long Length { get; } = length;
}
