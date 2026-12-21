namespace SunNet.Engine.Symbols;

/// <summary>What a class derives from.</summary>
/// <param name="Name">The base's name.</param>
/// <param name="Offset">Where it is in the class, or -1 for a virtual base.</param>
internal sealed record BaseModel(string Name, int Offset);
