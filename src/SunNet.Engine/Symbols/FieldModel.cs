namespace SunNet.Engine.Symbols;

/// <summary>A field of a class.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Type">Its type, written as <see cref="DwarfReader"/> does.</param>
/// <param name="Offset">Where it is in the class.</param>
/// <param name="Bit">The first of its bits from there, for a bit field.</param>
/// <param name="Bits">How many it has, 0 when it is no bit field.</param>
internal sealed record FieldModel(string Name, string Type, int Offset, int Bit = 0, int Bits = 0);
