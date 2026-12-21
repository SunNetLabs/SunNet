namespace SunNet;

/// <summary>The key of an action of the mod: the player may choose another in the mod's settings.</summary>
/// <param name="Key">The key, or <see cref="Key.None"/> when the player's choice is no key.</param>
public readonly record struct KeyBinding(Key Key)
{
    /// <summary>It is held.</summary>
    public bool IsDown => Input.IsDown(Key);

    /// <summary>It was pressed this frame.</summary>
    public bool WasPressed => Input.WasPressed(Key);
}
