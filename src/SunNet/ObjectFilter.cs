namespace SunNet;

/// <summary>Picks objects of the stage, by what they are and by the kind the stage gives them.</summary>
/// <param name="FirstType">The first actor type.</param>
/// <param name="LastType">The last actor type.</param>
/// <param name="Kind">The kind, as the stage names it: "WoodBlockCone". Empty for any.</param>
/// <param name="Index">Which of them, from 0, in the order every game loads them. -1 for each of them.</param>
public readonly record struct ObjectFilter(uint FirstType, uint LastType, string Kind = "", int Index = -1)
{
    /// <summary>Every object.</summary>
    public static ObjectFilter Any => new(0, uint.MaxValue);

    /// <summary>The objects of a kind.</summary>
    /// <param name="kind">The kind, as the stage names it: "WoodBlockCone".</param>
    public static ObjectFilter OfKind(string kind) => Any with { Kind = kind };

    /// <summary>The objects of an actor type.</summary>
    /// <param name="type">The whole number: 0x20000013 for the Shines.</param>
    public static ObjectFilter OfType(uint type) => new(type, type);

    /// <summary>The copy a server mod made.</summary>
    /// <param name="id">The id it gave it.</param>
    public static ObjectFilter Copy(int id) => Any with { Kind = $"@{id}" };

    /// <summary>One of them only.</summary>
    /// <param name="index">Which, from 0.</param>
    public ObjectFilter At(int index) => this with { Index = index };
}
