namespace SunNet.Engine.Symbols;

/// <summary>An enum of the game.</summary>
/// <param name="Name">Its name with its namespaces and class.</param>
/// <param name="Type">The integer it is kept in.</param>
/// <param name="Values">Its names and their values.</param>
internal sealed record EnumModel(string Name, string Type, IReadOnlyList<(string Name, long Value)> Values) : IOrdered
{
    /// <inheritdoc/>
    public long Order { get; init; }
}
