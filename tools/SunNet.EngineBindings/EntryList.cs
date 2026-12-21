namespace SunNet.EngineBindings;

/// <summary>A list the library looks up by place.</summary>
internal sealed class EntryList
{
    private readonly List<string> _entries = [];

    public bool IsEmpty => _entries.Count == 0;

    /// <summary>Adds something, unless it is there. Returns its place.</summary>
    public int Add(string entry)
    {
        int at = _entries.IndexOf(entry);
        if (at < 0)
        {
            at = _entries.Count;
            _entries.Add(entry);
        }

        return at;
    }

    /// <summary>The C# text of it.</summary>
    public override string ToString() => $"\"{string.Join("\\n", _entries).Replace("\t", "\\t", StringComparison.Ordinal)}\"";
}
