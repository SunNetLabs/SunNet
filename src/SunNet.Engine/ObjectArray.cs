namespace SunNet.Engine;

/// <summary>An array of the game whose objects are one after the other.</summary>
/// <typeparam name="T">What they are.</typeparam>
/// <param name="address">Where it is.</param>
/// <param name="length">How many it has.</param>
public readonly struct ObjectArray<T>(nint address, int length)
    where T : GameClass, IGameClass<T>
{
    /// <summary>How many it has.</summary>
    public int Length { get; } = length;

    /// <summary>One of the objects.</summary>
    /// <param name="index">Its place.</param>
    public T this[int index] => (uint)index < (uint)Length ? GameClass.At<T>(address + (index * T.LayoutOf.Size))!
        : throw new ArgumentOutOfRangeException(nameof(index));
}
