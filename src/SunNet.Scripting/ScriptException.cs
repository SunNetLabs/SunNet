namespace SunNet.Scripting;

/// <summary>What is wrong with a script, to show its author: a line for each error.</summary>
internal sealed class ScriptException(params string[] errors) : Exception(string.Join(Environment.NewLine, errors))
{
    /// <summary>The errors.</summary>
    public IReadOnlyList<string> Errors { get; } = errors;
}
