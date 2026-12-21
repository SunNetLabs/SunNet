using System.ComponentModel;

namespace SunNet.Engine;

/// <summary>How each type goes between C# and the game's functions, for the generator that writes the hooks of a mod.</summary>
/// <remarks>
/// A line for each, with tabs between: the C# type, the number the function has for it, how one is made of the other with $ for the value, what comes before a call,
/// "ref " when C# gives it so, and "h" when it is returned in a place the caller gives.
/// </remarks>
/// <param name="list">The lines.</param>
[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class GameTypesAttribute(string list) : Attribute
{
    /// <summary>The lines.</summary>
    public string List { get; } = list;
}
