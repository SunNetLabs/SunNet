namespace SunNet.Engine.Symbols;

/// <summary>A global variable of the game, or a static one of a class.</summary>
/// <param name="Name">Its name with its namespaces and class.</param>
/// <param name="Symbol">The linker's name for it.</param>
/// <param name="Type">Its type.</param>
internal sealed record GlobalModel(string Name, string Symbol, string Type) : IOrdered
{
    /// <inheritdoc/>
    public long Order { get; init; }
}
