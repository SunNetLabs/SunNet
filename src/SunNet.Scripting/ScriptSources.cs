namespace SunNet.Scripting;

/// <summary>The .cs files of a script's folder.</summary>
internal static class ScriptSources
{
    /// <summary>The files to compile: all of the folder's, but what an editor or a build leaves there.</summary>
    /// <param name="folder">The script's folder.</param>
    public static FileInfo[] Find(string folder)
    {
        var files = new List<FileInfo>();
        Add(new DirectoryInfo(folder), files);
        return [.. files.OrderBy(f => f.FullName, StringComparer.Ordinal)];
    }

    /// <summary>What changes when a file is saved, added, renamed or deleted.</summary>
    /// <param name="folder">The script's folder.</param>
    public static string Stamp(string folder)
    {
        try
        {
            return string.Join('|', Find(folder).Select(f => $"{f.FullName}*{f.LastWriteTimeUtc.Ticks}*{f.Length}"));
        }
        catch (IOException)
        {
            // An editor is replacing a file: there is more to see at the next look.
            return "";
        }
    }

    private static void Add(DirectoryInfo folder, List<FileInfo> files)
    {
        files.AddRange(folder.EnumerateFiles("*.cs"));
        foreach (DirectoryInfo inner in folder.EnumerateDirectories())
        {
            if (inner.Name is not ("bin" or "obj") && !inner.Name.StartsWith('.'))
            {
                Add(inner, files);
            }
        }
    }
}
