namespace SunNet.Engine;

/// <summary>Where a row of pointers to objects starts, as the game keeps it. How many there are is in another field, most often.</summary>
/// <typeparam name="T">The class of the objects.</typeparam>
/// <param name="Address">The address of the first pointer, or 0.</param>
public readonly unsafe record struct PointersTo<T>(nint Address)
    where T : GameClass, IGameClass<T>
{
    /// <summary>One of the objects, or null. Nothing tells the end of the row.</summary>
    /// <param name="index">Its place, from 0.</param>
    public T? this[int index]
    {
        get => GameClass.At<T>(((nint*)Address)[index]);
        set => ((nint*)Address)[index] = GameClass.To(value);
    }
}
