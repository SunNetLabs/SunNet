namespace SunNet.Scripting;

/// <summary>What came of compiling a script.</summary>
/// <param name="Version">What to run, or null when there are errors.</param>
/// <param name="Errors">What is wrong with it.</param>
/// <param name="Time">How long it took.</param>
internal sealed record BuiltScript(ScriptVersion? Version, IReadOnlyList<string> Errors, TimeSpan Time);
