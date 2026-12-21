namespace SunNet.Engine.Symbols;

/// <summary>What several source files of the game may tell differently.</summary>
internal interface IOrdered
{
    /// <summary>Where the source file it was read from comes among the others: the lowest counts, whatever the thread that comes first.</summary>
    long Order { get; }
}
