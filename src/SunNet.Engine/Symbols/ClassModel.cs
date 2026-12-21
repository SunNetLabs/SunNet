namespace SunNet.Engine.Symbols;

/// <summary>A class, struct or union of the game.</summary>
/// <param name="Name">Its name with its namespaces, as in C++.</param>
/// <param name="Size">Its size in bytes.</param>
internal sealed record ClassModel(string Name, int Size) : IOrdered
{
    /// <inheritdoc/>
    public long Order { get; init; }

    /// <summary>It is a union.</summary>
    public bool IsUnion { get; init; }

    public List<BaseModel> Bases { get; } = [];

    public List<FieldModel> Fields { get; } = [];

    public List<MethodModel> Methods { get; } = [];
}
