namespace SunNet;

/// <summary>An object of the game: Mario, an enemy, an item, a part of the stage. Good until the stage changes.</summary>
/// <param name="Address">Where it is in the game's memory, 0 for none.</param>
public readonly record struct GameObject(nint Address)
{
    /// <summary>There is no object.</summary>
    public bool IsNone => Address == 0;
}
