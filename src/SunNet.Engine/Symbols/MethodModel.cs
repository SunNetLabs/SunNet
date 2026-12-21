namespace SunNet.Engine.Symbols;

/// <summary>A function of the game.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Symbol">The linker's name for it: no other function has it.</param>
/// <param name="Returns">The type it returns.</param>
/// <param name="Parameters">What it takes, without the object it is called on.</param>
/// <param name="IsStatic">It is called on no object.</param>
/// <param name="Slot">Its place in the table of virtual functions, or -1.</param>
internal sealed record MethodModel(string Name, string Symbol, string Returns, IReadOnlyList<ParameterModel> Parameters, bool IsStatic, int Slot) : IOrdered
{
    /// <inheritdoc/>
    public long Order { get; init; }
}
