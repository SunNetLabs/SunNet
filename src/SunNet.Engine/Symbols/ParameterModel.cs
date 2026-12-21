namespace SunNet.Engine.Symbols;

/// <summary>A parameter of a function of the game.</summary>
/// <param name="Name">Its name, or "" when the game's headers give none.</param>
/// <param name="Type">Its type.</param>
internal sealed record ParameterModel(string Name, string Type);
