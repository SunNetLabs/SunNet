namespace SunNet.Engine;

/// <summary>Where an object of the game is. What takes one uses the object that is there, and makes none.</summary>
/// <param name="Address">Its address.</param>
public readonly record struct GamePointer(nint Address)
{
    /// <summary>Where an object is.</summary>
    /// <param name="of">The object, or null.</param>
    public static implicit operator GamePointer(GameClass? of) => new(of?.Pointer ?? 0);
}
