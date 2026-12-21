namespace SunNet.Engine.Symbols;

/// <summary>What the entries of a kind are made of.</summary>
/// <param name="Tag">What they are.</param>
/// <param name="HasChildren">Others are inside of them.</param>
/// <param name="Attributes">What they hold: the number of each attribute, its form, and its value when the form is that it is here.</param>
internal sealed record Abbreviation(DieTag Tag, bool HasChildren, (int Name, int Form, long Value)[] Attributes);
