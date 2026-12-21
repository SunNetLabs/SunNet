using System.ComponentModel;

namespace SunNet.Engine;

/// <summary>The functions of a class of the game, for the generator that writes the hooks of a mod.</summary>
/// <remarks>
/// A line for each, with tabs between: its name, its name for the linker, "s" when it is called on no object, what it returns and what it takes by their places in
/// <see cref="GameTypesAttribute"/>, the functions that share its code, and those that have a copy of it.
/// </remarks>
/// <param name="list">The lines.</param>
[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class GameFunctionsAttribute(string list) : Attribute
{
    /// <summary>The lines.</summary>
    public string List { get; } = list;
}
