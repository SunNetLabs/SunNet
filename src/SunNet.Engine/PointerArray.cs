namespace SunNet.Engine;

/// <summary>An array of the game that says where objects are.</summary>
/// <typeparam name="T">What they are.</typeparam>
/// <param name="address">Where it is.</param>
/// <param name="length">How many it has room for.</param>
public readonly unsafe struct PointerArray<T>(nint address, int length)
    where T : GameClass, IGameClass<T>
{
    /// <summary>How many it has room for.</summary>
    public int Length { get; } = length;

    /// <summary>One of the objects, or null for a place with none.</summary>
    /// <param name="index">Its place.</param>
    public T? this[int index]
    {
        get => GameClass.At<T>(*Place(index));
        set => *Place(index) = value?.Pointer ?? 0;
    }

    private nint* Place(int index) => (uint)index < (uint)Length ? (nint*)address + index : throw new ArgumentOutOfRangeException(nameof(index));
}
