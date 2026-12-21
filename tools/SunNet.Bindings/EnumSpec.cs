namespace SunNet.Bindings;

/// <summary>A C# enum and the C constants it is made of: an enum of the header, a prefix of its macros, or named ones.</summary>
internal sealed record EnumSpec(string Name, string Summary, string Prefix, string Base = "int", bool Flags = false, string[]? Members = null, string? Extra = null);
